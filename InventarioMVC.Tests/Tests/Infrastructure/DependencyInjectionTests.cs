using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using InventarioMVC.Application.DTOs;
using InventarioMVC.Application.Extensions;
using InventarioMVC.Application.Interfaces;
using InventarioMVC.Domain.Interfaces;
using InventarioMVC.Infrastructure.Data;
using InventarioMVC.Infrastructure.Extensions;
using InventarioMVC.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace InventarioMVC.Tests.Infrastructure
{
    /// <summary>
    /// Pruebas del registro de dependencias y de las transacciones de la unidad de trabajo.
    /// </summary>
    public class DependencyInjectionTests
    {
        private static IConfiguration Configuracion(string? proveedor) =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Provider"] = proveedor,
                    ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=pruebas;Trusted_Connection=true;Encrypt=false;"
                })
                .Build();

        private static ServiceProvider Contenedor(string? proveedor)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructureServices(Configuracion(proveedor));
            services.AddApplicationServices();
            return services.BuildServiceProvider();
        }

        [Fact]
        public async Task ModoDemo_RegistraLaBaseEnMemoriaYElServicioDeAplicacion()
        {
            await using var provider = Contenedor("InMemory");
            await using var scope = provider.CreateAsyncScope();

            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            unitOfWork.MovInventarioRepository.Should().BeOfType<EfMovInventarioRepository>();
            scope.ServiceProvider.GetRequiredService<IMovInventarioService>().Should().NotBeNull();
            scope.ServiceProvider.GetRequiredService<IValidator<CrearMovInventarioDTO>>().Should().NotBeNull();
            scope.ServiceProvider.GetRequiredService<IValidator<ActualizarMovInventarioDTO>>().Should().NotBeNull();
        }

        [Fact]
        public async Task ConSqlServer_UsaElRepositorioDeProcedimientosAlmacenados()
        {
            await using var provider = Contenedor(null);
            await using var scope = provider.CreateAsyncScope();

            var context = scope.ServiceProvider.GetRequiredService<InventarioDbContext>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            context.Database.IsSqlServer().Should().BeTrue();
            unitOfWork.MovInventarioRepository.Should().BeOfType<MovInventarioRepository>();
        }

        [Fact]
        public void UnitOfWork_SinDependencias_LanzaArgumentNullException()
        {
            var logger = NullLogger<MovInventarioRepository>.Instance;
            var act = () => new UnitOfWork(null!, logger);

            act.Should().Throw<ArgumentNullException>();
            var repo = () => new EfMovInventarioRepository(null!, (ILogger)logger);
            repo.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public async Task UnitOfWork_RevertirYLiberar_NoFallan()
        {
            var options = new DbContextOptionsBuilder<InventarioDbContext>()
                .UseInMemoryDatabase($"uow_{Guid.NewGuid()}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var unitOfWork = new UnitOfWork(new InventarioDbContext(options), NullLogger<MovInventarioRepository>.Instance);

            await unitOfWork.RevierteTransaccionAsync();
            await unitOfWork.IniciarTransaccionAsync();
            await unitOfWork.RevierteTransaccionAsync();
            await unitOfWork.IniciarTransaccionAsync();
            await unitOfWork.ConfirmarTransaccionAsync();
            await unitOfWork.IniciarTransaccionAsync();

            var act = async () => await unitOfWork.DisposeAsync();

            await act.Should().NotThrowAsync();
        }
    }
}
