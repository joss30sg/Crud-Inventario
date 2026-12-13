using System;
using System.Linq;
using FluentAssertions;
using InventarioMVC.Application.DTOs;
using InventarioMVC.Application.Mappers;
using InventarioMVC.Domain.Entities;
using Xunit;

namespace InventarioMVC.Tests.Application
{
    /// <summary>
    /// Pruebas del mapper real entre DTOs y la entidad de dominio.
    /// </summary>
    public class MovInventarioMapperTests
    {
        [Fact]
        public void CrearDto_ToEntity_CopiaTodosLosCampos()
        {
            var fecha = new DateTime(2026, 3, 15);
            var dto = new CrearMovInventarioDTO
            {
                CodCia = "001", CompaniaVenta3 = "CV1", AlmacenVenta = "ALM", TipoMovimiento = "TR",
                TipoDocumento = "GR", NroDocumento = "G-1", CodItem2 = "IT-1", Cantidad = 7,
                Proveedor = "Prov", AlmacenDestino = "ALM-2",
                DocRef1 = "R1", DocRef2 = "R2", DocRef3 = "R3", DocRef4 = "R4", DocRef5 = "R5",
                FechaTransaccion = fecha
            };

            var entity = dto.ToEntity();

            entity.Should().BeEquivalentTo(dto, o => o.ExcludingMissingMembers());
            entity.FechaTransaccion.Should().Be(fecha);
        }

        [Fact]
        public void ActualizarDto_ToEntity_SinFecha_UsaLaFechaActual()
        {
            var dto = new ActualizarMovInventarioDTO
            {
                CodCia = "001", CompaniaVenta3 = "CV1", AlmacenVenta = "ALM", TipoMovimiento = "EN",
                TipoDocumento = "FA", NroDocumento = "F-1", CodItem2 = "IT-1", Cantidad = 3,
                DocRef1 = "R1", DocRef5 = "R5", FechaTransaccion = null
            };

            var entity = dto.ToEntity();

            entity.Cantidad.Should().Be(3);
            entity.DocRef1.Should().Be("R1");
            entity.DocRef5.Should().Be("R5");
            entity.FechaTransaccion.Should().BeCloseTo(DateTime.Now, TimeSpan.FromMinutes(1));
        }

        [Fact]
        public void ActualizarDto_ToEntity_ConFecha_ConservaLaFecha()
        {
            var fecha = new DateTime(2026, 1, 2);
            var dto = new ActualizarMovInventarioDTO { CodCia = "001", TipoMovimiento = "SA", FechaTransaccion = fecha };

            dto.ToEntity().FechaTransaccion.Should().Be(fecha);
        }

        [Theory]
        [InlineData("EN", "ENTRADA")]
        [InlineData("SA", "SALIDA")]
        [InlineData("TR", "TRASLADO")]
        [InlineData("XX", "DESCONOCIDO")]
        public void Entity_ToDto_TraduceElTipoDeMovimiento(string tipo, string descripcion)
        {
            var entity = new MovInventario
            {
                CodCia = "001", CompaniaVenta3 = "CV1", AlmacenVenta = "ALM", TipoMovimiento = tipo,
                TipoDocumento = "FA", NroDocumento = "F-9", CodItem2 = "IT-9", Cantidad = 4,
                Proveedor = "Prov", AlmacenDestino = "ALM-2", DocRef2 = "R2", DocRef3 = "R3", DocRef4 = "R4",
                FechaTransaccion = new DateTime(2026, 5, 1)
            };

            var dto = entity.ToDto();

            dto.DescripcionTipo.Should().Be(descripcion);
            dto.FechaMovimiento.Should().Be(new DateTime(2026, 5, 1));
            dto.AlmacenDestino.Should().Be("ALM-2");
            dto.DocRef4.Should().Be("R4");
            entity.ToString().Should().Be("F-9 - IT-9 (4 unidades)");
        }

        [Fact]
        public void Coleccion_ToDto_ConvierteCadaElemento()
        {
            var entidades = new[]
            {
                new MovInventario { NroDocumento = "A", TipoMovimiento = "EN" },
                new MovInventario { NroDocumento = "B", TipoMovimiento = "SA" }
            };

            entidades.ToDto().Select(d => d.NroDocumento).Should().Equal("A", "B");
        }
    }
}
