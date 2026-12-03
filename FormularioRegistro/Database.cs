using Npgsql;

namespace FormularioRegistro;

public static class Database
{
    private const string Conexion =
        "Host=localhost;Port=5432;Database=registro_db;Username=postgres;Password=12345";

    // Crea la tabla si todavía no existe.
    public static void Inicializar()
    {
        using var con = new NpgsqlConnection(Conexion);
        con.Open();
        using var cmd = new NpgsqlCommand(@"
            CREATE TABLE IF NOT EXISTS personas (
                id       SERIAL PRIMARY KEY,
                nombre   VARCHAR(100) NOT NULL,
                cedula   VARCHAR(10)  NOT NULL,
                correo   VARCHAR(150) NOT NULL,
                telefono VARCHAR(20)  NOT NULL,


                CONSTRAINT uq_personas_cedula UNIQUE (cedula)
            );

            CREATE UNIQUE INDEX IF NOT EXISTS uq_personas_correo ON personas (LOWER(correo));", con);
        cmd.ExecuteNonQuery();
    }

    public static List<Persona> Listar()
    {
        var lista = new List<Persona>();
        using var con = new NpgsqlConnection(Conexion);
        con.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT nombre, cedula, correo, telefono FROM personas ORDER BY id", con);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
            lista.Add(new Persona(rd.GetString(0), rd.GetString(1), rd.GetString(2), rd.GetString(3)));
        return lista;
    }

    // Devuelve null si se guardó bien, o un mensaje de error si hay un duplicado.
    public static string? Insertar(Persona p)
    {
        try
        {
            using var con = new NpgsqlConnection(Conexion);
            con.Open();
            using var cmd = new NpgsqlCommand(
                @"INSERT INTO personas (nombre, cedula, correo, telefono)
                  VALUES (@n, @c, @e, @t)", con);
            // Los parámetros (@n, @c...) evitan la inyección SQL.
            cmd.Parameters.AddWithValue("n", p.Nombre);
            cmd.Parameters.AddWithValue("c", p.Cedula);
            cmd.Parameters.AddWithValue("e", p.Correo);
            cmd.Parameters.AddWithValue("t", p.Telefono);
            cmd.ExecuteNonQuery();
            return null;
        }
        // 23505 = código de PostgreSQL para "violación de restricción única".
        // ConstraintName nos dice cuál regla se rompió: cédula o correo.
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return ex.ConstraintName switch
            {
                "uq_personas_cedula" => "Esa cédula ya está registrada.",
                "uq_personas_correo" => "Ese correo ya está registrado.",
                _ => "Ya existe un registro con esos datos."
            };
        }
    }

    public static void Eliminar(string cedula)
    {
        using var con = new NpgsqlConnection(Conexion);
        con.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM personas WHERE cedula = @c", con);
        cmd.Parameters.AddWithValue("c", cedula);
        cmd.ExecuteNonQuery();
    }
}