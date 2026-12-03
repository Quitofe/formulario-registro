using System.ComponentModel;
using System.Net.Mail;

namespace FormularioRegistro;

// Modelo de datos: cada fila de la tabla es una Persona.
public record Persona(string Nombre, string Cedula, string Correo, string Telefono);

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new RegistroForm());
    }
}

public class RegistroForm : Form
{
    // ───────── DATOS ─────────
    private readonly BindingList<Persona> _personas = new();


    // ───────── CONTROLES ─────────
    private TextBox txtNombre = null!, txtCedula = null!, txtCorreo = null!, txtTelefono = null!;
    private Label lblMensaje = null!;
    private DataGridView grid = null!;

    // ───────── COLORES ─────────
    private static readonly Color Azul = Color.FromArgb(37, 99, 235);
    private static readonly Color Fondo = Color.FromArgb(243, 244, 246);
    private static readonly Color Rojo = Color.FromArgb(220, 38, 38);
    private static readonly Color Verde = Color.FromArgb(22, 163, 74);

    public RegistroForm()
    {
        try { Database.Inicializar(); }
        catch (Exception ex)
        {
            MessageBox.Show("No se pudo conectar a PostgreSQL.\n\n" + ex.Message,
                "Error de conexión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.Exit(1);
        }
        ConstruirInterfaz();
        foreach (var p in Database.Listar()) _personas.Add(p);
    }

    // ═════════════ INTERFAZ ═════════════
    private void ConstruirInterfaz()
    {
        Text = "Registro de personas";
        Size = new Size(920, 580);
        MinimumSize = new Size(820, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Fondo;
        Font = new Font("Segoe UI", 10);

        // Encabezado
        var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Azul };
        header.Controls.Add(new Label
        {
            Text = "Registro de personas",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 18),
            AutoSize = true,
            Location = new Point(24, 18)
        });
        Controls.Add(header);

        // Tarjeta blanca con los campos
        var card = new Panel
        {
            BackColor = Color.White,
            Location = new Point(24, 94),
            Size = new Size(330, 430),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
        };
        Controls.Add(card);

        txtNombre = CrearCampo(card, "Nombre completo", 14);
        txtCedula = CrearCampo(card, "Cédula (10 dígitos)", 84);
        txtCorreo = CrearCampo(card, "Correo electrónico", 154);
        txtTelefono = CrearCampo(card, "Teléfono", 224);

        var btnGuardar = CrearBoton("Guardar", Azul, 326);
        btnGuardar.Click += BtnGuardar_Click;
        card.Controls.Add(btnGuardar);

        var btnEliminar = CrearBoton("Eliminar seleccionado", Color.FromArgb(107, 114, 128), 372);
        btnEliminar.Click += BtnEliminar_Click;
        card.Controls.Add(btnEliminar);

        lblMensaje = new Label
        {
            Location = new Point(20, 292),
            Size = new Size(290, 26),
            Font = new Font("Segoe UI Semibold", 9.5f)
        };
        card.Controls.Add(lblMensaje);

        // Tabla
        grid = new DataGridView
        {
            Location = new Point(378, 94),
            Size = new Size(500, 430),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            DataSource = _personas,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 38,
            RowTemplate = { Height = 32 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Azul;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        Controls.Add(grid);
    }

    private TextBox CrearCampo(Panel padre, string etiqueta, int y)
    {
        padre.Controls.Add(new Label
        {
            Text = etiqueta,
            ForeColor = Color.FromArgb(75, 85, 99),
            AutoSize = true,
            Location = new Point(20, y + 6)
        });
        var tb = new TextBox
        {
            Location = new Point(20, y + 30),
            Size = new Size(290, 28),
            BorderStyle = BorderStyle.FixedSingle
        };
        padre.Controls.Add(tb);
        return tb;
    }

    private static Button CrearBoton(string texto, Color color, int y) => new()
    {
        Text = texto,
        Location = new Point(20, y),
        Size = new Size(290, 38),
        BackColor = color,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI Semibold", 10),
        Cursor = Cursors.Hand,
        FlatAppearance = { BorderSize = 0 }
    };

    // ═════════════ LÓGICA ═════════════

    private void BtnGuardar_Click(object? sender, EventArgs e)
    {
        string nombre = txtNombre.Text.Trim();
        string cedula = txtCedula.Text.Trim();
        string correo = txtCorreo.Text.Trim();
        string telefono = txtTelefono.Text.Trim();

        // 1) Validaciones de formato (campos vacíos, cédula, correo)
        if (nombre == "" || cedula == "" || correo == "" || telefono == "")
        { Mostrar("Completa todos los campos.", false); return; }

        if (cedula.Length != 10 || !cedula.All(char.IsDigit))
        { Mostrar("La cédula debe tener 10 números.", false); txtCedula.Focus(); return; }

        if (!CorreoValido(correo))
        { Mostrar("El correo no es válido.", false); txtCorreo.Focus(); return; }

        // 2) ★★★ VALIDACIÓN DE DUPLICADOS ★★★
        // Se intenta guardar en la base de datos. Como las columnas Cedula y Correo
        // son UNIQUE (ver Database.cs), la base rechaza el dato si ya existe y
        // Insertar devuelve un mensaje de error. Si hay error, se muestra y se hace
        // "return": el registro NO se agrega a la tabla de la pantalla.
        var persona = new Persona(nombre, cedula, correo.ToLowerInvariant(), telefono);
        string? error = Database.Insertar(persona);
        if (error != null)
        {
            Mostrar(error, false);
            return;
        }

        // 3) Solo si la base lo aceptó, se muestra en la tabla
        _personas.Add(persona);

        LimpiarCampos();
        Mostrar("¡Registro guardado!", true);
    }

    private void BtnEliminar_Click(object? sender, EventArgs e)
    {
        if (grid.CurrentRow?.DataBoundItem is not Persona p)
        { Mostrar("Selecciona una fila para eliminar.", false); return; }

        Database.Eliminar(p.Cedula);   // se borra de la base de datos
        _personas.Remove(p);          // y de la tabla en pantalla
        Mostrar("Registro eliminado.", true);
    }

    private static bool CorreoValido(string correo)
    {
        try { return new MailAddress(correo).Address == correo; }
        catch { return false; }
    }

    private void Mostrar(string texto, bool exito)
    {
        lblMensaje.ForeColor = exito ? Verde : Rojo;
        lblMensaje.Text = texto;
    }

    private void LimpiarCampos()
    {
        txtNombre.Clear(); txtCedula.Clear(); txtCorreo.Clear(); txtTelefono.Clear();
        txtNombre.Focus();
    }
}