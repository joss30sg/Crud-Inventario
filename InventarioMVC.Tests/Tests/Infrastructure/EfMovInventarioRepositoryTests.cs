using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using InventarioMVC.Domain.Entities;
using InventarioMVC.Infrastructure.Data;
using InventarioMVC.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace InventarioMVC.Tests.Infrastructure
{
    /// <summary>
    /// Pruebas del repositorio del modo demo (base en memoria), que reemplaza a los procedimientos almacenados.
    /// </summary>
    public class EfMovInventarioRepositoryTests : IDisposable
    {
        private readonly InventarioDbContext _context;
        private readonly UnitOfWork _unitOfWork;

        public EfMovInventarioRepositoryTests()
        {
            var options = new DbContextOptionsBuilder<InventarioDbContext>()
                .UseInMemoryDatabase($"inventario_{Guid.NewGuid()}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            _context = new InventarioDbContext(options);
            DemoDataSeeder.Seed(_context);
            _unitOfWork = new UnitOfWork(_context, NullLogger<MovInventarioRepository>.Instance);
        }

        public void Dispose() => _context.Dispose();

        private static MovInventario Nuevo(string nro, string tipo = "EN") => new()
        {
            CodCia = "001",
            CompaniaVenta3 = "CV1",
            AlmacenVenta = "ALM-LIMA",
            TipoMovimiento = tipo,
            TipoDocumento = "FA",
            NroDocumento = nro,
            CodItem2 = "ITEM-PRUEBA",
            Cantidad = 5,
            FechaTransaccion = DateTime.Today.AddDays(1)
        };

        [Fact]
        public void UnitOfWork_SinSqlServer_UsaElRepositorioDelModoDemo()
        {
            _unitOfWork.MovInventarioRepository.Should().BeOfType<EfMovInventarioRepository>();
        }

        [Fact]
        public async Task ObtenerConPaginacion_OrdenaPorFechaDescendenteYPagina()
        {
            var (items, total) = await _unitOfWork.MovInventarioRepository.ObtenerConPaginacionAsync(1, 5);

            total.Should().Be(15);
            items.Should().HaveCount(5);
            items.Select(m => m.FechaTransaccion).Should().BeInDescendingOrder();
        }

        [Fact]
        public async Task ObtenerConPaginacion_FiltraPorNumeroParcialYTipo()
        {
            var (porNumero, _) = await _unitOfWork.MovInventarioRepository.ObtenerConPaginacionAsync(1, 50, searchTerm: "BOL");
            var (salidas, totalSalidas) = await _unitOfWork.MovInventarioRepository.ObtenerConPaginacionAsync(1, 50, filterTipo: "SA");

            porNumero.Should().OnlyContain(m => m.NroDocumento.Contains("BOL"));
            salidas.Should().OnlyContain(m => m.TipoMovimiento == "SA");
            totalSalidas.Should().Be(6);
        }

        [Fact]
        public async Task ObtenerConPaginacion_BuscaTambienPorCodigoDeProductoSinDistinguirMayusculas()
        {
            var (items, total) = await _unitOfWork.MovInventarioRepository.ObtenerConPaginacionAsync(1, 50, searchTerm: "laptop");

            total.Should().Be(3);
            items.Should().OnlyContain(m => m.CodItem2 == "LAPTOP-HP-14");
        }

        [Fact]
        public async Task Crear_Actualizar_Eliminar_FuncionanDeExtremoAExtremo()
        {
            var repo = _unitOfWork.MovInventarioRepository;
            var mov = Nuevo("FAC-9999");

            await repo.CrearAsync(mov);
            mov.Cantidad = 42;
            await repo.ActualizarAsync(mov);
            var leido = await repo.ObtenerPorIdAsync("001", "CV1", "ALM-LIMA", "EN", "FA", "FAC-9999", "ITEM-PRUEBA");
            leido!.Cantidad.Should().Be(42);

            await repo.EliminarAsync("001", "CV1", "ALM-LIMA", "EN", "FA", "FAC-9999", "ITEM-PRUEBA");
            (await repo.ObtenerPorIdAsync("001", "CV1", "ALM-LIMA", "EN", "FA", "FAC-9999", "ITEM-PRUEBA")).Should().BeNull();
        }

        [Fact]
        public async Task Crear_Duplicado_Falla()
        {
            var repo = _unitOfWork.MovInventarioRepository;
            await repo.CrearAsync(Nuevo("FAC-8888"));

            var act = () => repo.CrearAsync(Nuevo("FAC-8888"));

            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task Actualizar_O_Eliminar_Inexistente_LanzaKeyNotFound()
        {
            var repo = _unitOfWork.MovInventarioRepository;

            await ((Func<Task>)(() => repo.ActualizarAsync(Nuevo("NO-EXISTE")))).Should().ThrowAsync<KeyNotFoundException>();
            await ((Func<Task>)(() => repo.EliminarAsync("001", "CV1", "ALM-LIMA", "EN", "FA", "NO-EXISTE", "X"))).Should().ThrowAsync<KeyNotFoundException>();
        }

        [Fact]
        public async Task Transaccion_EnMemoria_NoFalla()
        {
            await _unitOfWork.IniciarTransaccionAsync();
            await _unitOfWork.MovInventarioRepository.CrearAsync(Nuevo("FAC-7777"));
            await _unitOfWork.ConfirmarTransaccionAsync();

            (await _unitOfWork.MovInventarioRepository.ObtenerPorTipoMovimientoAsync("EN")).Should().Contain(m => m.NroDocumento == "FAC-7777");
        }
    }
}
