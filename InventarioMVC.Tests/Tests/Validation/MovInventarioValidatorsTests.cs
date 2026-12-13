using System;
using FluentValidation.TestHelper;
using InventarioMVC.Application.DTOs;
using InventarioMVC.Application.Validators;
using Xunit;

namespace InventarioMVC.Tests.Validation
{
    /// <summary>
    /// Pruebas de los validadores reales de FluentValidation.
    /// </summary>
    public class MovInventarioValidatorsTests
    {
        private readonly CrearMovInventarioValidator _crear = new();
        private readonly ActualizarMovInventarioValidator _actualizar = new();

        private static CrearMovInventarioDTO Valido() => new()
        {
            CodCia = "001", CompaniaVenta3 = "CV1", AlmacenVenta = "ALM-01", TipoMovimiento = "EN",
            TipoDocumento = "FA", NroDocumento = "F-1", CodItem2 = "IT-1", Cantidad = 1,
            FechaTransaccion = DateTime.Today
        };

        [Fact]
        public void Crear_ConDatosValidos_NoTieneErrores()
        {
            _crear.TestValidate(Valido()).ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Crear_SinCamposObligatorios_ReportaCadaCampo()
        {
            var resultado = _crear.TestValidate(new CrearMovInventarioDTO
            {
                CodCia = "", CompaniaVenta3 = "", AlmacenVenta = "", TipoMovimiento = "",
                TipoDocumento = "", NroDocumento = "", CodItem2 = "", Cantidad = 0,
                FechaTransaccion = DateTime.Today
            });

            resultado.ShouldHaveValidationErrorFor(x => x.CodCia);
            resultado.ShouldHaveValidationErrorFor(x => x.CompaniaVenta3);
            resultado.ShouldHaveValidationErrorFor(x => x.AlmacenVenta);
            resultado.ShouldHaveValidationErrorFor(x => x.TipoMovimiento);
            resultado.ShouldHaveValidationErrorFor(x => x.TipoDocumento);
            resultado.ShouldHaveValidationErrorFor(x => x.NroDocumento);
            resultado.ShouldHaveValidationErrorFor(x => x.CodItem2);
            resultado.ShouldHaveValidationErrorFor(x => x.Cantidad);
        }

        [Fact]
        public void Crear_ConValoresDemasiadoLargosOFuturos_ReportaErrores()
        {
            var dto = Valido();
            dto.CodCia = "123456";
            dto.CompaniaVenta3 = "123456";
            dto.AlmacenVenta = new string('A', 11);
            dto.TipoDocumento = "FAC";
            dto.NroDocumento = new string('N', 51);
            dto.CodItem2 = new string('I', 51);
            dto.Proveedor = new string('P', 101);
            dto.AlmacenDestino = new string('D', 51);
            dto.FechaTransaccion = DateTime.Now.AddDays(2);

            var resultado = _crear.TestValidate(dto);

            resultado.ShouldHaveValidationErrorFor(x => x.CodCia);
            resultado.ShouldHaveValidationErrorFor(x => x.CompaniaVenta3);
            resultado.ShouldHaveValidationErrorFor(x => x.AlmacenVenta);
            resultado.ShouldHaveValidationErrorFor(x => x.TipoDocumento);
            resultado.ShouldHaveValidationErrorFor(x => x.NroDocumento);
            resultado.ShouldHaveValidationErrorFor(x => x.CodItem2);
            resultado.ShouldHaveValidationErrorFor(x => x.Proveedor);
            resultado.ShouldHaveValidationErrorFor(x => x.AlmacenDestino);
            resultado.ShouldHaveValidationErrorFor(x => x.FechaTransaccion);
        }

        [Theory]
        [InlineData("EN", true)]
        [InlineData("SA", true)]
        [InlineData("TR", true)]
        [InlineData("XX", false)]
        public void Crear_SoloAceptaTiposDeMovimientoConocidos(string tipo, bool esValido)
        {
            var dto = Valido();
            dto.TipoMovimiento = tipo;

            var resultado = _crear.TestValidate(dto);

            if (esValido) resultado.ShouldNotHaveValidationErrorFor(x => x.TipoMovimiento);
            else resultado.ShouldHaveValidationErrorFor(x => x.TipoMovimiento);
        }

        [Fact]
        public void Actualizar_ConDatosValidos_NoTieneErrores()
        {
            _actualizar.TestValidate(new ActualizarMovInventarioDTO { Cantidad = 5, Proveedor = "Prov" })
                .ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Actualizar_ConDatosInvalidos_ReportaErrores()
        {
            var resultado = _actualizar.TestValidate(new ActualizarMovInventarioDTO
            {
                Cantidad = 0,
                Proveedor = new string('P', 101),
                AlmacenDestino = new string('D', 51),
                FechaTransaccion = DateTime.Now.AddDays(2)
            });

            resultado.ShouldHaveValidationErrorFor(x => x.Cantidad);
            resultado.ShouldHaveValidationErrorFor(x => x.Proveedor);
            resultado.ShouldHaveValidationErrorFor(x => x.AlmacenDestino);
            resultado.ShouldHaveValidationErrorFor(x => x.FechaTransaccion);
        }
    }
}
