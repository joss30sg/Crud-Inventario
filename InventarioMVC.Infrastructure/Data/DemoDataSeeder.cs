using InventarioMVC.Domain.Entities;

namespace InventarioMVC.Infrastructure.Data
{
    /// <summary>
    /// Movimientos de ejemplo para el modo demo con base de datos en memoria.
    /// Con SQL Server los datos iniciales vienen de los scripts de la carpeta "Base de Datos".
    /// </summary>
    public static class DemoDataSeeder
    {
        public static void Seed(InventarioDbContext context)
        {
            if (context.MovInventario.Any())
            {
                return;
            }

            var hoy = DateTime.Today;
            var datos = new (string Tipo, string Doc, string Nro, string Item, int Cantidad, string? Proveedor, string Almacen, string? Destino, int DiasAtras)[]
            {
                ("EN", "FA", "FAC-0001", "LAPTOP-HP-14", 25, "Tech Import SAC", "ALM-LIMA", null, 28),
                ("EN", "FA", "FAC-0002", "MONITOR-27", 40, "Visual Perú SRL", "ALM-LIMA", null, 27),
                ("EN", "FA", "FAC-0003", "TECLADO-MEC", 60, "Periféricos Andinos", "ALM-LIMA", null, 25),
                ("EN", "GR", "GR-0101", "MOUSE-INAL", 100, "Periféricos Andinos", "ALM-AQP", null, 24),
                ("SA", "BV", "BOL-0501", "LAPTOP-HP-14", 3, null, "ALM-LIMA", null, 20),
                ("SA", "FA", "FAC-0502", "MONITOR-27", 5, null, "ALM-LIMA", null, 18),
                ("TR", "GR", "GR-0201", "TECLADO-MEC", 15, null, "ALM-LIMA", "ALM-AQP", 16),
                ("EN", "FA", "FAC-0004", "SILLA-ERGO", 12, "Muebles Oficina SAC", "ALM-AQP", null, 14),
                ("SA", "BV", "BOL-0503", "MOUSE-INAL", 20, null, "ALM-AQP", null, 12),
                ("SA", "FA", "FAC-0504", "SILLA-ERGO", 2, null, "ALM-AQP", null, 10),
                ("TR", "GR", "GR-0202", "LAPTOP-HP-14", 4, null, "ALM-LIMA", "ALM-TRU", 8),
                ("EN", "FA", "FAC-0005", "DISCO-SSD-1TB", 30, "Tech Import SAC", "ALM-TRU", null, 6),
                ("SA", "BV", "BOL-0505", "DISCO-SSD-1TB", 7, null, "ALM-TRU", null, 4),
                ("EN", "GR", "GR-0102", "WEBCAM-HD", 18, "Visual Perú SRL", "ALM-LIMA", null, 2),
                ("SA", "FA", "FAC-0506", "TECLADO-MEC", 6, null, "ALM-AQP", null, 1),
            };

            foreach (var d in datos)
            {
                context.MovInventario.Add(new MovInventario
                {
                    CodCia = "001",
                    CompaniaVenta3 = "CV1",
                    AlmacenVenta = d.Almacen,
                    TipoMovimiento = d.Tipo,
                    TipoDocumento = d.Doc,
                    NroDocumento = d.Nro,
                    CodItem2 = d.Item,
                    Cantidad = d.Cantidad,
                    Proveedor = d.Proveedor,
                    AlmacenDestino = d.Destino,
                    FechaTransaccion = hoy.AddDays(-d.DiasAtras).AddHours(9 + d.DiasAtras % 8)
                });
            }

            context.SaveChanges();
        }
    }
}
