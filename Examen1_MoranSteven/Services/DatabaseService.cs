using Examen1_MoranSteven.Models;
using SQLite;

namespace Examen1_MoranSteven.Services;

public class DatabaseService
{
    private readonly SQLiteAsyncConnection _database;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public DatabaseService(string databasePath)
    {
        _database = new SQLiteAsyncConnection(databasePath);
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized)
                return;

            await _database.CreateTableAsync<Variedad>();
            await _database.CreateTableAsync<Caja>();
            await _database.CreateTableAsync<Bonche>();

            if (await _database.Table<Variedad>().CountAsync() == 0)
            {
                await _database.InsertAllAsync(new[]
                {
                    new Variedad { Nombre = "Freedom", Color = "Rojo", LongitudMinCm = 40, LongitudMaxCm = 80 },
                    new Variedad { Nombre = "Explorer", Color = "Rojo oscuro", LongitudMinCm = 40, LongitudMaxCm = 80 },
                    new Variedad { Nombre = "Vendela", Color = "Crema", LongitudMinCm = 40, LongitudMaxCm = 80 }
                });
            }

            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<IReadOnlyList<Variedad>> ObtenerVariedadesAsync()
    {
        await InitializeAsync();
        return await _database.Table<Variedad>().OrderBy(v => v.Nombre).ToListAsync();
    }

    public async Task<bool> CargarDatosDemostracionAsync()
    {
        await InitializeAsync();
        var cajasExistentes = await _database.Table<Caja>().ToListAsync();
        if (cajasExistentes.Any(c => c.CodigoEtiqueta.StartsWith("DEMO-", StringComparison.OrdinalIgnoreCase)))
            return false;

        var variedades = await _database.Table<Variedad>().ToListAsync();
        var freedom = variedades.FirstOrDefault(v => v.Nombre == "Freedom")
            ?? throw new InvalidOperationException("No se encontró la variedad de demostración Freedom.");
        var explorer = variedades.FirstOrDefault(v => v.Nombre == "Explorer")
            ?? throw new InvalidOperationException("No se encontró la variedad de demostración Explorer.");
        var vendela = variedades.FirstOrDefault(v => v.Nombre == "Vendela")
            ?? throw new InvalidOperationException("No se encontró la variedad de demostración Vendela.");

        await _database.RunInTransactionAsync(connection =>
        {
            var cajaQb = new Caja
            {
                Cliente = "DEMO · Cliente de prueba",
                TipoCaja = "QB",
                CodigoEtiqueta = "DEMO-QB-001",
                Estado = "Armando"
            };
            connection.Insert(cajaQb);

            var bonchesQb = new[]
            {
                new Bonche { CajaId = cajaQb.Id, VariedadId = freedom.Id, Bloque = "A-01", Cosechador = "Ana Demo", Tallos = 25, LongitudCm = 60 },
                new Bonche { CajaId = cajaQb.Id, VariedadId = explorer.Id, Bloque = "A-02", Cosechador = "Luis Demo", Tallos = 25, LongitudCm = 65 },
                new Bonche { CajaId = cajaQb.Id, VariedadId = vendela.Id, Bloque = "B-01", Cosechador = "Sofía Demo", Tallos = 25, LongitudCm = 70 },
                new Bonche { CajaId = cajaQb.Id, VariedadId = freedom.Id, Bloque = "B-02", Cosechador = "Carlos Demo", Tallos = 20, LongitudCm = 80 },
                new Bonche { CajaId = cajaQb.Id, VariedadId = explorer.Id, Bloque = "C-01", Cosechador = "Ana Demo", Tallos = 25, LongitudCm = 60, Rechazado = true, CausaRechazo = "Daño visible en los pétalos" }
            };
            connection.InsertAll(bonchesQb);

            var cajaHb = new Caja
            {
                Cliente = "DEMO · Cliente de prueba",
                TipoCaja = "HB",
                CodigoEtiqueta = "DEMO-HB-001",
                Estado = "Cerrada",
                FechaCierre = DateTime.Now
            };
            connection.Insert(cajaHb);

            var variedadesPorBonche = new[] { freedom, explorer, vendela, freedom, explorer, vendela, freedom, explorer };
            var bonchesHb = variedadesPorBonche.Select((variedad, index) => new Bonche
            {
                CajaId = cajaHb.Id,
                VariedadId = variedad.Id,
                Bloque = $"D-{index + 1:00}",
                Cosechador = index % 2 == 0 ? "María Demo" : "José Demo",
                Tallos = index == 7 ? 20 : 25,
                LongitudCm = index == 7 ? 80 : 55 + index * 3
            }).ToList();
            connection.InsertAll(bonchesHb);
        });

        return true;
    }

    public async Task<IReadOnlyList<CajaResumen>> ObtenerCajasAsync()
    {
        await InitializeAsync();
        var cajas = await _database.Table<Caja>().OrderByDescending(c => c.Id).ToListAsync();
        var bonches = await _database.Table<Bonche>().ToListAsync();

        return cajas.Select(caja =>
        {
            var deCaja = bonches.Where(b => b.CajaId == caja.Id).ToList();
            return new CajaResumen
            {
                Caja = caja,
                TotalBonches = deCaja.Count,
                TotalTallos = deCaja.Sum(b => b.Tallos),
                VariedadesDistintas = deCaja.Select(b => b.VariedadId).Distinct().Count()
            };
        }).ToList();
    }

    public async Task<Caja?> ObtenerCajaAsync(int id)
    {
        await InitializeAsync();
        return await _database.Table<Caja>().Where(c => c.Id == id).FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<Bonche>> ObtenerBonchesAsync(int cajaId)
    {
        await InitializeAsync();
        return await _database.Table<Bonche>().Where(b => b.CajaId == cajaId).OrderBy(b => b.Id).ToListAsync();
    }

    public async Task<int> GuardarCajaAsync(Caja caja)
    {
        await InitializeAsync();
        ValidarCaja(caja);

        if (caja.Id == 0)
        {
            caja.Estado = "Armando";
            caja.FechaCierre = null;
            return await _database.InsertAsync(caja);
        }

        var existente = await ObtenerCajaAsync(caja.Id);
        if (existente is null)
            throw new InvalidOperationException("La caja ya no existe.");
        if (existente.Estado == "Cerrada")
            throw new InvalidOperationException("Una caja cerrada no se puede editar. Debe reabrirla primero.");

        if (caja.TipoCaja == "QB")
        {
            var bonchesAceptados = await ObtenerBonchesAsync(caja.Id);
            if (bonchesAceptados.Count(b => !b.Rechazado) > 4)
                throw new InvalidOperationException("No se puede cambiar a QB: la caja ya supera el máximo de 4 bonches aceptados.");
        }

        caja.Estado = existente.Estado;
        caja.FechaCierre = existente.FechaCierre;
        caja.MotivoReapertura = existente.MotivoReapertura;
        return await _database.UpdateAsync(caja);
    }

    public async Task GuardarBoncheAsync(Bonche bonche)
    {
        await InitializeAsync();
        var caja = await ObtenerCajaAsync(bonche.CajaId);
        if (caja is null)
            throw new InvalidOperationException("La caja seleccionada no existe.");
        if (caja.Estado == "Cerrada")
            throw new InvalidOperationException("No se puede modificar una caja cerrada. Reábrala primero.");

        var variedad = await _database.Table<Variedad>().Where(v => v.Id == bonche.VariedadId).FirstOrDefaultAsync();
        if (variedad is null)
            throw new InvalidOperationException("Seleccione una variedad válida.");
        if (string.IsNullOrWhiteSpace(bonche.Bloque))
            throw new InvalidOperationException("El bloque es obligatorio.");
        if (string.IsNullOrWhiteSpace(bonche.Cosechador))
            throw new InvalidOperationException("El nombre del cosechador es obligatorio.");
        var tallosEsperados = bonche.LongitudCm >= 80 ? 20 : 25;
        if (bonche.Tallos != tallosEsperados)
            throw new InvalidOperationException(bonche.LongitudCm >= 80
                ? "Un bonche de 80 cm o más debe tener exactamente 20 tallos."
                : "Un bonche menor de 80 cm debe tener exactamente 25 tallos.");
        if (bonche.LongitudCm < variedad.LongitudMinCm || bonche.LongitudCm > variedad.LongitudMaxCm)
            throw new InvalidOperationException($"La longitud debe estar entre {variedad.LongitudMinCm} y {variedad.LongitudMaxCm} cm para {variedad.Nombre}.");
        if (bonche.Rechazado && string.IsNullOrWhiteSpace(bonche.CausaRechazo))
            throw new InvalidOperationException("Debe indicar la causa del rechazo.");
        if (!bonche.Rechazado)
            bonche.CausaRechazo = null;

        var existentes = await ObtenerBonchesAsync(bonche.CajaId);
        if (!bonche.Rechazado)
        {
            var limite = caja.TipoCaja == "QB" ? 4 : 8;
            var aceptados = existentes.Count(b => !b.Rechazado && b.Id != bonche.Id);
            if (aceptados >= limite)
                throw new InvalidOperationException($"Una caja {caja.TipoCaja} admite como máximo {limite} bonches aceptados. Los rechazados no cuentan para el límite.");
        }

        if (bonche.Id == 0)
            await _database.InsertAsync(bonche);
        else
        {
            var original = existentes.FirstOrDefault(b => b.Id == bonche.Id);
            if (original is null)
                throw new InvalidOperationException("El bonche que intenta editar ya no existe en esta caja.");
            await _database.UpdateAsync(bonche);
        }
    }

    public async Task CerrarCajaAsync(int cajaId)
    {
        await InitializeAsync();
        var caja = await ObtenerCajaAsync(cajaId) ?? throw new InvalidOperationException("La caja no existe.");
        if (caja.Estado == "Cerrada")
            return;

        var bonches = await ObtenerBonchesAsync(cajaId);
        if (!bonches.Any(b => !b.Rechazado))
            throw new InvalidOperationException("No se puede cerrar una caja vacía o que solo contiene bonches rechazados.");

        caja.Estado = "Cerrada";
        caja.FechaCierre = DateTime.Now;
        await _database.UpdateAsync(caja);
    }

    public async Task ReabrirCajaAsync(int cajaId, string motivo)
    {
        await InitializeAsync();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("Debe indicar el motivo de reapertura.");

        var caja = await ObtenerCajaAsync(cajaId) ?? throw new InvalidOperationException("La caja no existe.");
        if (caja.Estado != "Cerrada")
            return;

        caja.Estado = "Armando";
        caja.FechaCierre = null;
        caja.MotivoReapertura = motivo.Trim();
        await _database.UpdateAsync(caja);
    }

    public async Task<IReadOnlyList<BoncheRechazado>> ObtenerRechazosAsync()
    {
        await InitializeAsync();
        var rechazos = await _database.Table<Bonche>().Where(b => b.Rechazado).OrderByDescending(b => b.Id).ToListAsync();
        var cajas = await _database.Table<Caja>().ToListAsync();
        var variedades = await _database.Table<Variedad>().ToListAsync();
        var cajaPorId = cajas.ToDictionary(c => c.Id);
        var variedadPorId = variedades.ToDictionary(v => v.Id);

        return rechazos.Select(b => new BoncheRechazado
        {
            Bonche = b,
            CajaEtiqueta = cajaPorId.TryGetValue(b.CajaId, out var caja) ? caja.CodigoEtiqueta : "Caja eliminada",
            Cliente = cajaPorId.TryGetValue(b.CajaId, out caja) ? caja.Cliente : string.Empty,
            Variedad = variedadPorId.TryGetValue(b.VariedadId, out var variedad) ? variedad.Nombre : "Variedad desconocida"
        }).ToList();
    }

    private static void ValidarCaja(Caja caja)
    {
        if (string.IsNullOrWhiteSpace(caja.Cliente))
            throw new InvalidOperationException("El nombre del cliente es obligatorio.");
        if (caja.TipoCaja is not ("QB" or "HB"))
            throw new InvalidOperationException("Seleccione el tipo QB o HB.");
        if (string.IsNullOrWhiteSpace(caja.CodigoEtiqueta))
            throw new InvalidOperationException("El código de etiqueta es obligatorio.");
    }
}
