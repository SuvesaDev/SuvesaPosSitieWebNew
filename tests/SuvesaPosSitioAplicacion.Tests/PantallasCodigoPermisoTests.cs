using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SuvesaPosSitioAplicacion.Tests;

/// <summary>
/// El permiso de una pantalla se comprueba por el Codigo que declara su &lt;AppPantalla&gt;. Si ese código no existe en el catálogo de seguridad
/// del API, ningún rol puede tenerlo: la pantalla solo la abre Super Administración y el resto ve «Sin permiso» aunque su rol tenga activada la
/// función (el menú sí la muestra, porque su nodo lleva el código bueno). Así pasó con «Trámite de cobro» (VENTAS.TRAMITE_COBRO contra
/// VENTAS.TRAMITE_DE_COBRO). Esta prueba lo vigila para todas las pantallas.
/// </summary>
public class PantallasCodigoPermisoTests
{
    private static HashSet<string> CodigosDeLaSemilla()
    {
        var asm = Assembly.GetExecutingAssembly();
        var recurso = asm.GetManifestResourceNames().Single(n => n.EndsWith("seed-seguridad.json"));
        using var r = new StreamReader(asm.GetManifestResourceStream(recurso)!);
        var doc = JsonDocument.Parse(r.ReadToEnd());
        var codigos = new HashSet<string>(StringComparer.Ordinal);
        foreach (var m in doc.RootElement.GetProperty("modulos").EnumerateArray())
        {
            codigos.Add(m.GetProperty("codigo").GetString()!);
            foreach (var f in m.GetProperty("funciones").EnumerateArray())
                codigos.Add(f.GetProperty("codigo").GetString()!);
        }
        return codigos;
    }

    private static string CarpetaViews()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var views = Path.Combine(dir.FullName, "src", "SuvesaPosSitioAplicacion", "Views");
            if (Directory.Exists(views)) return views;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("No se encontró src/SuvesaPosSitioAplicacion/Views subiendo desde " + AppContext.BaseDirectory);
    }

    [Fact]
    public void Todo_Codigo_literal_de_AppPantalla_existe_en_la_semilla_del_api()
    {
        var conocidos = CodigosDeLaSemilla();
        var etiqueta = new Regex("<AppPantalla\\b(?<attrs>[^>]*)>", RegexOptions.Singleline);
        var codigo = new Regex("\\bCodigo=\"(?<c>[^\"@]+)\"");
        var omite = new Regex("\\bOmitirPermiso=\"true\"", RegexOptions.IgnoreCase);

        var revisadas = 0;
        var mal = new List<string>();
        foreach (var archivo in Directory.EnumerateFiles(CarpetaViews(), "*.razor", SearchOption.AllDirectories))
            foreach (Match t in etiqueta.Matches(File.ReadAllText(archivo)))
            {
                var attrs = t.Groups["attrs"].Value;
                if (omite.IsMatch(attrs)) continue;                       // no comprueba permiso (p. ej. el portal de reportes)
                var m = codigo.Match(attrs);
                if (!m.Success) continue;                                  // sin código fijo: lo resuelve el título o viene de una variable
                revisadas++;
                if (!conocidos.Contains(m.Groups["c"].Value))
                    mal.Add($"{Path.GetRelativePath(CarpetaViews(), archivo)}: {m.Groups["c"].Value}");
            }

        Assert.True(revisadas > 20, $"Se esperaban muchas pantallas con código fijo y solo se revisaron {revisadas}: ¿cambió la forma de declararlo?");
        Assert.True(mal.Count == 0,
            "Pantallas cuyo Codigo no existe en seed-seguridad.json (ningún rol puede tenerlo; solo Super Administración las abre): "
            + string.Join(" | ", mal));
    }
}
