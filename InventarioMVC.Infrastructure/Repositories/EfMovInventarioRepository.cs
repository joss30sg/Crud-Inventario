using InventarioMVC.Domain.Entities;
using InventarioMVC.Domain.Interfaces;
using InventarioMVC.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventarioMVC.Infrastructure.Repositories
{
    /// <summary>
    /// Repositorio con consultas LINQ, para el modo demo con base de datos en memoria
    /// (Database__Provider=InMemory), donde no existen los procedimientos almacenados.
    /// Reproduce el comportamiento de los procedimientos: búsqueda parcial por número de documento,
    /// filtro por tipo y orden por fecha descendente. Con SQL Server se usa MovInventarioRepository.
    /// </summary>
    public class EfMovInventarioRepository : IMovInventarioRepository
    {
        private readonly InventarioDbContext _context;
        private readonly ILogger _logger;

        public EfMovInventarioRepository(InventarioDbContext context, ILogger logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private IQueryable<MovInventario> Ordenados() =>
            _context.MovInventario.AsNoTracking()
                .OrderByDescending(m => m.FechaTransaccion)
                .ThenByDescending(m => m.NroDocumento);

        private Task<MovInventario?> BuscarAsync(
            string codCia, string companiaVenta3, string almacenVenta,
            string tipoMovimiento, string tipoDocumento, string nroDocumento, string codItem2) =>
            _context.MovInventario.FirstOrDefaultAsync(m =>
                m.CodCia == codCia &&
                m.CompaniaVenta3 == companiaVenta3 &&
                m.AlmacenVenta == almacenVenta &&
                m.TipoMovimiento == tipoMovimiento &&
                m.TipoDocumento == tipoDocumento &&
                m.NroDocumento == nroDocumento &&
                m.CodItem2 == codItem2);

        public async Task<IEnumerable<MovInventario>> ObtenerTodosAsync() =>
            await Ordenados().ToListAsync();

        public async Task<MovInventario?> ObtenerPorIdAsync(
            string codCia, string companiaVenta3, string almacenVenta,
            string tipoMovimiento, string tipoDocumento, string nroDocumento, string codItem2)
        {
            var movimiento = await BuscarAsync(codCia, companiaVenta3, almacenVenta, tipoMovimiento, tipoDocumento, nroDocumento, codItem2);
            if (movimiento != null)
            {
                _context.Entry(movimiento).State = EntityState.Detached;
            }
            return movimiento;
        }

        public async Task<(IEnumerable<MovInventario> Items, int Total)> ObtenerConPaginacionAsync(
            int pageNumber, int pageSize, string? searchTerm = null, string? filterTipo = null)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 1000) pageSize = 1000;

            var query = Ordenados();
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                // Igual que MovInventarioRepository: busca en número de documento y código de producto, sin distinguir mayúsculas
                var termino = searchTerm.Trim().ToLower();
                query = query.Where(m =>
                    m.NroDocumento.ToLower().Contains(termino) ||
                    m.CodItem2.ToLower().Contains(termino));
            }
            if (!string.IsNullOrWhiteSpace(filterTipo))
            {
                query = query.Where(m => m.TipoMovimiento == filterTipo);
            }

            var total = await query.CountAsync();
            var items = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
            return (items, total);
        }

        public async Task<MovInventario> CrearAsync(MovInventario movimiento)
        {
            var existente = await BuscarAsync(movimiento.CodCia, movimiento.CompaniaVenta3, movimiento.AlmacenVenta,
                movimiento.TipoMovimiento, movimiento.TipoDocumento, movimiento.NroDocumento, movimiento.CodItem2);
            if (existente != null)
            {
                throw new InvalidOperationException($"Ya existe el movimiento {movimiento.NroDocumento} para el ítem {movimiento.CodItem2}");
            }

            _context.MovInventario.Add(movimiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Movimiento creado (modo demo): {NroDocumento}", movimiento.NroDocumento);
            return movimiento;
        }

        public async Task<MovInventario> ActualizarAsync(MovInventario movimiento)
        {
            var existente = await BuscarAsync(movimiento.CodCia, movimiento.CompaniaVenta3, movimiento.AlmacenVenta,
                movimiento.TipoMovimiento, movimiento.TipoDocumento, movimiento.NroDocumento, movimiento.CodItem2)
                ?? throw new KeyNotFoundException($"Movimiento {movimiento.NroDocumento} no encontrado");

            _context.Entry(existente).CurrentValues.SetValues(movimiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Movimiento actualizado (modo demo): {NroDocumento}", movimiento.NroDocumento);
            return movimiento;
        }

        public async Task EliminarAsync(
            string codCia, string companiaVenta3, string almacenVenta,
            string tipoMovimiento, string tipoDocumento, string nroDocumento, string codItem2)
        {
            var existente = await BuscarAsync(codCia, companiaVenta3, almacenVenta, tipoMovimiento, tipoDocumento, nroDocumento, codItem2)
                ?? throw new KeyNotFoundException($"Movimiento {nroDocumento} no encontrado");

            _context.MovInventario.Remove(existente);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Movimiento eliminado (modo demo): {NroDocumento}", nroDocumento);
        }

        public async Task<IEnumerable<MovInventario>> ObtenerPorTipoMovimientoAsync(string tipoMovimiento) =>
            await Ordenados().Where(m => m.TipoMovimiento == tipoMovimiento).ToListAsync();

        public async Task<IEnumerable<MovInventario>> ObtenerPorAlmacenAsync(string almacen) =>
            await Ordenados().Where(m => m.AlmacenVenta == almacen).ToListAsync();
    }
}
