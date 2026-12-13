using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using InventarioMVC.Application.DTOs;
using InventarioMVC.Application.Services;
using InventarioMVC.Domain.Interfaces;
using InventarioMVC.Infrastructure.Data;
using InventarioMVC.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace InventarioMVC.Tests.Application
{
    /// <summary>
    /// Pruebas del servicio de aplicación con el repositorio real del modo demo (base en memoria).
    /// </summary>
    public class MovInventarioServiceTests : IDisposable
    {
        private readonly InventarioDbContext _context;
        private readonly MovInventarioService _service;

        public MovInventarioServiceTests()
        {
            var options = new DbContextOptionsBuilder<InventarioDbContext>()
                .UseInMemoryDatabase($"servicio_{Guid.NewGuid()}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            _context = new InventarioDbContext(options);
            var unitOfWork = new UnitOfWork(_context, NullLogger<MovInventarioRepository>.Instance);
            _service = new MovInventarioService(unitOfWork, NullLogger<MovInventarioService>.Instance);
        }

        public void Dispose() => _context.Dispose();

        private static CrearMovInventarioDTO Nuevo(string nro, string tipo = "EN", string almacen = "ALM-01") => new()
        {
            CodCia = "001",
            CompaniaVenta3 = "CV1",
            AlmacenVenta = almacen,
            TipoMovimiento = tipo,
            TipoDocumento = "FA",
            NroDocumento = nro,
            CodItem2 = "ITEM-01",
            Cantidad = 10,
            Proveedor = "Proveedor SAC",
            FechaTransaccion = DateTime.Today
        };

        [Fact]
        public void Constructor_SinDependencias_LanzaArgumentNullException()
        {
            var logger = NullLogger<MovInventarioService>.Instance;
            var act1 = () => new MovInventarioService(null!, logger);
            var act2 = () => new MovInventarioService(Mock.Of<IUnitOfWork>(), null!);

            act1.Should().Throw<ArgumentNullException>();
            act2.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public async Task CrearAsync_GuardaElMovimientoYLoDevuelveConSuDescripcion()
        {
            var creado = await _service.CrearAsync(Nuevo("DOC-1", "SA"));

            creado.NroDocumento.Should().Be("DOC-1");
            creado.DescripcionTipo.Should().Be("SALIDA");
            _context.MovInventario.Count().Should().Be(1);
        }

        [Fact]
        public async Task ObtenerPorIdAsync_DevuelveElMovimientoONullSiNoExiste()
        {
            await _service.CrearAsync(Nuevo("DOC-2"));

            var encontrado = await _service.ObtenerPorIdAsync("001", "CV1", "ALM-01", "EN", "FA", "DOC-2", "ITEM-01");
            var inexistente = await _service.ObtenerPorIdAsync("001", "CV1", "ALM-01", "EN", "FA", "NO-EXISTE", "ITEM-01");

            encontrado.Should().NotBeNull();
            encontrado!.Proveedor.Should().Be("Proveedor SAC");
            inexistente.Should().BeNull();
        }

        [Fact]
        public async Task ObtenerTodosAsync_CalculaLaPaginacion()
        {
            for (var i = 1; i <= 5; i++)
            {
                await _service.CrearAsync(Nuevo($"DOC-{i:00}"));
            }

            var pagina1 = await _service.ObtenerTodosAsync(pageNumber: 1, pageSize: 2);
            var pagina3 = await _service.ObtenerTodosAsync(pageNumber: 3, pageSize: 2);

            pagina1.TotalItems.Should().Be(5);
            pagina1.TotalPages.Should().Be(3);
            pagina1.Items.Should().HaveCount(2);
            pagina1.HasPreviousPage.Should().BeFalse();
            pagina1.HasNextPage.Should().BeTrue();
            pagina3.Items.Should().HaveCount(1);
            pagina3.HasPreviousPage.Should().BeTrue();
            pagina3.HasNextPage.Should().BeFalse();
        }

        [Fact]
        public async Task ObtenerTodosAsync_FiltraPorTextoYTipo()
        {
            await _service.CrearAsync(Nuevo("ENT-1", "EN"));
            await _service.CrearAsync(Nuevo("SAL-1", "SA"));

            var resultado = await _service.ObtenerTodosAsync(1, 10, searchTerm: "sal", filterTipo: "SA");

            resultado.Items.Should().ContainSingle().Which.NroDocumento.Should().Be("SAL-1");
        }

        [Fact]
        public async Task ActualizarAsync_CambiaLosDatosDelMovimiento()
        {
            await _service.CrearAsync(Nuevo("DOC-3"));

            var actualizado = await _service.ActualizarAsync(new ActualizarMovInventarioDTO
            {
                CodCia = "001",
                CompaniaVenta3 = "CV1",
                AlmacenVenta = "ALM-01",
                TipoMovimiento = "EN",
                TipoDocumento = "FA",
                NroDocumento = "DOC-3",
                CodItem2 = "ITEM-01",
                Cantidad = 99,
                Proveedor = "Otro proveedor"
            });

            actualizado.Cantidad.Should().Be(99);
            var guardado = await _service.ObtenerPorIdAsync("001", "CV1", "ALM-01", "EN", "FA", "DOC-3", "ITEM-01");
            guardado!.Cantidad.Should().Be(99);
            guardado.Proveedor.Should().Be("Otro proveedor");
        }

        [Fact]
        public async Task EliminarAsync_QuitaElMovimiento()
        {
            await _service.CrearAsync(Nuevo("DOC-4"));

            await _service.EliminarAsync("001", "CV1", "ALM-01", "EN", "FA", "DOC-4", "ITEM-01");

            _context.MovInventario.Should().BeEmpty();
        }

        [Fact]
        public async Task ObtenerPorTipoYPorAlmacen_FiltranLosMovimientos()
        {
            await _service.CrearAsync(Nuevo("A-1", "EN", "ALM-LIMA"));
            await _service.CrearAsync(Nuevo("A-2", "TR", "ALM-LIMA"));
            await _service.CrearAsync(Nuevo("A-3", "TR", "ALM-CUSCO"));

            var traslados = await _service.ObtenerPorTipoAsync("TR");
            var lima = await _service.ObtenerPorAlmacenAsync("ALM-LIMA");

            traslados.Select(m => m.NroDocumento).Should().BeEquivalentTo(new[] { "A-2", "A-3" });
            traslados.Should().OnlyContain(m => m.DescripcionTipo == "TRASLADO");
            lima.Select(m => m.NroDocumento).Should().BeEquivalentTo(new[] { "A-1", "A-2" });
        }

        [Fact]
        public async Task Errores_DelRepositorio_SePropaganAlLlamador()
        {
            var repositorio = new Mock<IMovInventarioRepository>(MockBehavior.Strict);
            var error = new InvalidOperationException("Fallo de base de datos");
            repositorio.Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<string?>())).ThrowsAsync(error);
            repositorio.Setup(r => r.ObtenerPorIdAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(error);
            repositorio.Setup(r => r.CrearAsync(It.IsAny<InventarioMVC.Domain.Entities.MovInventario>())).ThrowsAsync(error);
            repositorio.Setup(r => r.ActualizarAsync(It.IsAny<InventarioMVC.Domain.Entities.MovInventario>())).ThrowsAsync(error);
            repositorio.Setup(r => r.EliminarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(error);
            repositorio.Setup(r => r.ObtenerPorTipoMovimientoAsync(It.IsAny<string>())).ThrowsAsync(error);
            repositorio.Setup(r => r.ObtenerPorAlmacenAsync(It.IsAny<string>())).ThrowsAsync(error);
            var unitOfWork = new Mock<IUnitOfWork>();
            unitOfWork.SetupGet(u => u.MovInventarioRepository).Returns(repositorio.Object);
            var service = new MovInventarioService(unitOfWork.Object, NullLogger<MovInventarioService>.Instance);

            await service.Invoking(s => s.ObtenerTodosAsync()).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.ObtenerPorIdAsync("1", "2", "3", "EN", "5", "6", "7")).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.CrearAsync(Nuevo("X"))).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.ActualizarAsync(new ActualizarMovInventarioDTO())).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.EliminarAsync("1", "2", "3", "EN", "5", "6", "7")).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.ObtenerPorTipoAsync("EN")).Should().ThrowAsync<InvalidOperationException>();
            await service.Invoking(s => s.ObtenerPorAlmacenAsync("ALM")).Should().ThrowAsync<InvalidOperationException>();
        }
    }
}
