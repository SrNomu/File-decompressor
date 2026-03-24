using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;

namespace AutoZipProGUI
{
    public class AutoZipProForm : Form
    {
        private Button btnExtrair;
        private Button btnCancelar;
        private Button btnPausar;
        private TreeView treeArquivos;
        private TextBox txtDestino;
        private ProgressBar progressBar;
        private CheckBox chkSenha;
        private TextBox txtSenha;
        private Label lblTempo;

        private string pastaDestino;
        private CancellationTokenSource cts;
        private ManualResetEventSlim pauseEvent = new ManualResetEventSlim(true);
        private Point lastPoint;

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AutoZipProForm());
        }

        public AutoZipProForm()
        {
            this.Text = "";
            this.Width = 390;
            this.Height = 430;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ColorTranslator.FromHtml("#212121");
            this.Opacity = 0.95;

            // Barra de título
            Panel barraTitulo = new Panel() { Height = 30, Dock = DockStyle.Top, BackColor = ColorTranslator.FromHtml("#303030") };
            Label titulo = new Label() { Text = "AutoZip Pro", ForeColor = Color.White, Left = 10, Top = 5, AutoSize = true };
            Button btnFechar = new Button() { Text = "X", ForeColor = Color.White, BackColor = ColorTranslator.FromHtml("#303030"), FlatStyle = FlatStyle.Flat, Width = 30, Height = 30, Dock = DockStyle.Right };
            btnFechar.FlatAppearance.BorderSize = 0;
            btnFechar.Click += (s, e) => this.Close();
            barraTitulo.Controls.Add(titulo);
            barraTitulo.Controls.Add(btnFechar);
            barraTitulo.MouseDown += (s, e) => { lastPoint = new Point(e.X, e.Y); };
            barraTitulo.MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    this.Location = new Point(this.Location.X + e.X - lastPoint.X, this.Location.Y + e.Y - lastPoint.Y);
            };
            this.Controls.Add(barraTitulo);

            // Label seletor
            Label lblSeletor = new Label() { Text = "Selecione os arquivos:", Left = 20, Top = 40, Width = 200, ForeColor = Color.White, BackColor = this.BackColor };
            this.Controls.Add(lblSeletor);

            // TreeView customizado
            treeArquivos = new TreeView()
            {
                Left = 20,
                Top = 65,
                Width = 350,
                Height = 180,
                CheckBoxes = false,
                BackColor = ColorTranslator.FromHtml("#212121"),
                ForeColor = Color.White,
                DrawMode = TreeViewDrawMode.OwnerDrawText
            };
            treeArquivos.BeforeExpand += TreeArquivos_BeforeExpand;
            treeArquivos.NodeMouseClick += TreeArquivos_NodeMouseClick;
            treeArquivos.DrawNode += TreeArquivos_DrawNode;
            this.Controls.Add(treeArquivos);
            PopularEsteComputador();

            // Checkbox de senha
            chkSenha = new CheckBox() { Text = "As pastas possuem senha?", Left = 20, Top = 255, Width = 180, ForeColor = Color.White, BackColor = this.BackColor };
            chkSenha.CheckedChanged += (s, e) => txtSenha.Enabled = chkSenha.Checked;
            this.Controls.Add(chkSenha);

            txtSenha = new TextBox() { Left = 200, Top = 255, Width = 170, Enabled = false, UseSystemPasswordChar = true, BackColor = ColorTranslator.FromHtml("#212121"), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(txtSenha);

            // Destino
            Label lblDestino = new Label() { Text = "Pasta de destino:", Left = 20, Top = 285, Width = 200, ForeColor = Color.White, BackColor = this.BackColor };
            this.Controls.Add(lblDestino);

            txtDestino = new TextBox() { Left = 20, Top = lblDestino.Top + lblDestino.Height + 5, Width = 300, ReadOnly = true, BackColor = ColorTranslator.FromHtml("#212121"), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            this.Controls.Add(txtDestino);

            Button btnSelecionarDestino = new Button() { Text = "...", Left = 330, Top = txtDestino.Top, Width = 40, BackColor = ColorTranslator.FromHtml("#424242"), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnSelecionarDestino.FlatAppearance.BorderSize = 0;
            btnSelecionarDestino.Click += BtnSelecionarDestino_Click;
            this.Controls.Add(btnSelecionarDestino);

            // Botões
            btnExtrair = new Button() { Text = "Extrair", Left = 20, Top = 350, Width = 60, Height = 30, BackColor = ColorTranslator.FromHtml("#424242"), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnExtrair.FlatAppearance.BorderSize = 0;
            btnExtrair.Click += BtnExtrair_Click;
            this.Controls.Add(btnExtrair);

            btnCancelar = new Button() { Text = "Cancelar", Left = 110, Top = 350, Width = 60, Height = 30, Visible = false, BackColor = ColorTranslator.FromHtml("#424242"), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnCancelar.FlatAppearance.BorderSize = 0;
            btnCancelar.Click += BtnCancelar_Click;
            this.Controls.Add(btnCancelar);

            btnPausar = new Button() { Text = "Pausar", Left = 260, Top = 350, Width = 60, Height = 30, Visible = false, BackColor = ColorTranslator.FromHtml("#424242"), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnPausar.FlatAppearance.BorderSize = 0;
            btnPausar.Click += BtnPausar_Click;
            this.Controls.Add(btnPausar);

            lblTempo = new Label() { Text = "", Left = 345, Top = 355, Width = 120, ForeColor = Color.White, BackColor = this.BackColor };
            this.Controls.Add(lblTempo);

            progressBar = new ProgressBar() { Left = 20, Top = 395, Width = 350, Height = 20, ForeColor = Color.White, BackColor = ColorTranslator.FromHtml("#303030") };
            this.Controls.Add(progressBar);
        }

        // Toggle seleção apenas para arquivos suportados
        private void TreeArquivos_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node.Tag != null && File.Exists(e.Node.Tag.ToString()))
            {
                e.Node.Checked = !e.Node.Checked;
                treeArquivos.Invalidate();
            }
        }

        // Desenho customizado do TreeView
        private void TreeArquivos_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null) return;

            string nodePath = e.Node.Tag as string;
            bool isFile = nodePath != null && File.Exists(nodePath);

            // Define cores
            Color backColor = (e.State & TreeNodeStates.Selected) != 0 ? Color.DarkBlue : treeArquivos.BackColor;
            Color foreColor = (e.State & TreeNodeStates.Selected) != 0 ? Color.White : Color.White;

            // Preenche fundo do nó
            e.Graphics.FillRectangle(new SolidBrush(backColor), e.Bounds);

            int xOffset = e.Bounds.X;

            // Desenha checkbox apenas para arquivos
            if (isFile)
            {
                int checkboxSize = 16;
                Rectangle cbRect = new Rectangle(
                    e.Bounds.X,
                    e.Bounds.Y + (e.Bounds.Height - checkboxSize) / 2,
                    checkboxSize,
                    checkboxSize
                );
                ControlPaint.DrawCheckBox(e.Graphics, cbRect, e.Node.Checked ? ButtonState.Checked : ButtonState.Normal);
                xOffset += checkboxSize + 2;
            }

            // Desenha o texto do nó
            e.Graphics.DrawString(e.Node.Text ?? "", treeArquivos.Font, new SolidBrush(foreColor), xOffset, e.Bounds.Y + 2);

            // Desenha borda de seleção
            if ((e.State & TreeNodeStates.Selected) != 0)
                e.Graphics.DrawRectangle(Pens.LightBlue, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
        }

        private void BtnPausar_Click(object sender, EventArgs e)
        {
            if (btnPausar.Text == "Pausar")
            {
                pauseEvent.Reset();
                btnPausar.Text = "Continuar";
                lblTempo.Text = "Extração pausada";
            }
            else
            {
                pauseEvent.Set();
                btnPausar.Text = "Pausar";
            }
        }

        private void BtnCancelar_Click(object sender, EventArgs e) => cts?.Cancel();

        private async void BtnExtrair_Click(object sender, EventArgs e)
        {
            var arquivosParaExtrair = new System.Collections.Generic.List<string>();
            foreach (TreeNode node in treeArquivos.Nodes)
                ColetarArquivosMarcados(node, arquivosParaExtrair);

            if (arquivosParaExtrair.Count == 0)
            {
                MessageBox.Show("Selecione ao menos um arquivo para extrair.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrEmpty(txtDestino.Text))
            {
                MessageBox.Show("Selecione a pasta de destino.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnCancelar.Visible = true;
            btnPausar.Visible = true;
            btnExtrair.Enabled = false;

            cts = new CancellationTokenSource();
            progressBar.Value = 0;
            progressBar.Maximum = arquivosParaExtrair.Count;

            DateTime inicio = DateTime.Now;

            try
            {
                for (int i = 0; i < arquivosParaExtrair.Count; i++)
                {
                    cts.Token.ThrowIfCancellationRequested();
                    pauseEvent.Wait();

                    string senha = chkSenha.Checked ? txtSenha.Text : null;

                    int resultado = 0;
                    if (!string.IsNullOrEmpty(senha))
                        resultado = await Task.Run(() => Executar7z($"x \"{arquivosParaExtrair[i]}\" -o\"{txtDestino.Text}\" -p{senha} -y"), cts.Token);
                    else
                        resultado = await Task.Run(() => Executar7z($"x \"{arquivosParaExtrair[i]}\" -o\"{txtDestino.Text}\" -y"), cts.Token);

                    progressBar.Value += 1;

                    TimeSpan tempoDecorrido = DateTime.Now - inicio;
                    int restantes = arquivosParaExtrair.Count - i - 1;
                    double tempoMedioPorArquivo = tempoDecorrido.TotalSeconds / (i + 1);
                    TimeSpan estimativaRestante = TimeSpan.FromSeconds(tempoMedioPorArquivo * restantes);

                    if (pauseEvent.IsSet)
                        lblTempo.Text = $"Tempo restante: {estimativaRestante.Minutes:D2}:{estimativaRestante.Seconds:D2}";
                }

                MessageBox.Show("Processo concluído!", "AutoZip Pro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Extração cancelada.", "AutoZip Pro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                btnCancelar.Visible = false;
                btnPausar.Visible = false;
                btnExtrair.Enabled = true;
                btnPausar.Text = "Pausar";
                lblTempo.Text = "";
            }
        }

        private void ColetarArquivosMarcados(TreeNode node, System.Collections.Generic.List<string> lista)
        {
            if (node.Checked && node.Tag != null && File.Exists(node.Tag.ToString()))
                lista.Add(node.Tag.ToString());

            foreach (TreeNode child in node.Nodes)
                ColetarArquivosMarcados(child, lista);
        }

        private int Executar7z(string argumentos)
{
    string[] possiveisCaminhos = new string[]
    {
        "7z.exe", // tenta usar PATH
        @"C:\Program Files\7-Zip\7z.exe",
        @"C:\Program Files (x86)\7-Zip\7z.exe"
    };

    foreach (var caminho in possiveisCaminhos)
    {
        try
        {
            Process proc = Process.Start(new ProcessStartInfo
            {
                FileName = caminho,
                Arguments = argumentos,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            proc.WaitForExit();
            return proc.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Tenta o próximo caminho
        }
    }

    MessageBox.Show("Não foi possível localizar o 7-Zip (7z.exe). Instale o 7-Zip ou adicione-o ao PATH.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
    return -1;
}


        private void BtnSelecionarDestino_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Selecione a pasta de destino" };
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                pastaDestino = fbd.SelectedPath;
                txtDestino.Text = pastaDestino;
            }
        }

        private void PopularEsteComputador()
        {
            treeArquivos.Nodes.Clear();
            TreeNode root = new TreeNode("Este Computador");
            treeArquivos.Nodes.Add(root);

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                TreeNode driveNode = new TreeNode(drive.Name) { Tag = drive.RootDirectory.FullName };
                driveNode.Nodes.Add("Carregando...");
                root.Nodes.Add(driveNode);
            }

            root.Expand();
        }

        private void TreeArquivos_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "Carregando...")
            {
                e.Node.Nodes.Clear();
                string path = e.Node.Tag?.ToString();
                if (path == null) return;

                try
                {
                    foreach (string pasta in Directory.GetDirectories(path))
                    {
                        TreeNode pastaNode = new TreeNode(Path.GetFileName(pasta)) { Tag = pasta };
                        pastaNode.Nodes.Add("Carregando...");
                        e.Node.Nodes.Add(pastaNode);
                    }

                    foreach (string arquivo in Directory.GetFiles(path))
                    {
                        string ext = Path.GetExtension(arquivo).ToLower();
                        if (ext == ".zip" || ext == ".rar" || ext == ".7z")
                        {
                            TreeNode arquivoNode = new TreeNode(Path.GetFileName(arquivo)) { Tag = arquivo, Checked = false };
                            e.Node.Nodes.Add(arquivoNode);
                        }
                    }
                }
                catch { }
            }
        }
    }
}
