using System;
using System.Drawing;
using System.Windows.Forms;
using SIGEPOSTA.Datos;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Configura la conexión a SQL Server (se guarda en el almacenamiento aislado de esta PC).</summary>
    public class FrmConexion : Form
    {
        private TextBox txtCadena;
        private ComboBox cmbPlantillas;

        public FrmConexion()
        {
            Text = "Conexión a SQL Server";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(560, 300);

            cmbPlantillas = UI.ConEtiqueta(this, "Plantillas frecuentes", UI.Cmb(), 15, 10, 530);
            cmbPlantillas.Items.AddRange(new object[] {
                @"LocalDB (viene con Visual Studio)  →  (localdb)\MSSQLLocalDB",
                @"SQL Server Express  →  .\SQLEXPRESS",
                @"SQL Server local  →  localhost",
                @"Servidor con usuario y contraseña (SQL Server Authentication)"
            });
            cmbPlantillas.SelectedIndexChanged += delegate
            {
                switch (cmbPlantillas.SelectedIndex)
                {
                    case 0: txtCadena.Text = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=SIGEPOSTA;Integrated Security=True;Connect Timeout=20"; break;
                    case 1: txtCadena.Text = @"Data Source=.\SQLEXPRESS;Initial Catalog=SIGEPOSTA;Integrated Security=True;Connect Timeout=20"; break;
                    case 2: txtCadena.Text = @"Data Source=localhost;Initial Catalog=SIGEPOSTA;Integrated Security=True;Connect Timeout=20"; break;
                    default: txtCadena.Text = @"Data Source=NOMBRE_SERVIDOR;Initial Catalog=SIGEPOSTA;User ID=sa;Password=SU_CLAVE;Connect Timeout=20"; break;
                }
            };

            txtCadena = UI.ConEtiqueta(this, "Cadena de conexión", new TextBox(), 15, 70, 530);
            txtCadena.Multiline = true; txtCadena.Height = 90;
            txtCadena.Text = Conexion.Cadena;

            Label nota = UI.Lbl("La base de datos SIGEPOSTA se crea automáticamente la primera vez. No necesita ejecutar scripts manualmente.", 15, 172, 530);
            nota.Height = 34; nota.ForeColor = Color.DimGray;
            Controls.Add(nota);

            Controls.Add(UI.Btn("Probar conexión", 15, 250, 130, delegate
            {
                string error;
                Cursor = Cursors.WaitCursor;
                bool ok = Conexion.Probar(txtCadena.Text, out error);
                Cursor = Cursors.Default;
                if (ok) UI.Info("Conexión exitosa con el servidor SQL.");
                else UI.Error("No se pudo conectar:\n\n" + error);
            }));
            Button guardar = UI.Btn("Guardar", 365, 250, 85, delegate
            {
                try { Conexion.Guardar(txtCadena.Text); DialogResult = DialogResult.OK; }
                catch (Exception ex) { UI.Error("Cadena de conexión inválida:\n" + ex.Message); }
            });
            Controls.Add(guardar);
            Button cancelar = UI.Btn("Cancelar", 460, 250, 85, null);
            cancelar.DialogResult = DialogResult.Cancel;
            Controls.Add(cancelar);
            CancelButton = cancelar;
        }
    }
}
