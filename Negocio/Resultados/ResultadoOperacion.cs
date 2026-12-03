namespace AutenticacionSegura.Negocio.Resultados;

public class ResultadoOperacion
{
    public List<string> Errores { get; } = new();
    public bool Exitoso => Errores.Count == 0;

    public static ResultadoOperacion Ok() => new();

    public static ResultadoOperacion Falla(string error)
    {
        var r = new ResultadoOperacion();
        r.Errores.Add(error);
        return r;
    }

    public static ResultadoOperacion Falla(IEnumerable<string> errores)
    {
        var r = new ResultadoOperacion();
        r.Errores.AddRange(errores);
        return r;
    }
}

public enum ResultadoLogin
{
    Exitoso,
    Fallido,
    Bloqueado,
    Deshabilitada
}
