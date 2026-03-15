using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace gsd1
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // ─── Lógica de autenticação ───────────────────────────────────────────────

    static class Auth
    {
        public static readonly string Arquivo = "senhas.txt";

        public static string Hashear(string input)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = sha256.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // Retorna null se a senha for válida, ou a mensagem de erro
        public static string VerificarSenha(string senha, string username)
        {
            if (senha.Length < 10)
                return "Senha muito curta! (mínimo 10 caracteres)";
            if (senha.ToLowerInvariant().Contains(username.ToLowerInvariant()))
                return "Senha não pode conter o nome de usuário!";
            if (senha.Contains(':') || senha.Contains(' '))
                return "Senha não pode conter ':' ou espaços!";

            bool temMaiuscula = false, temMinuscula = false, temEspecial = false;
            foreach (char c in senha)
            {
                if (char.IsUpper(c)) temMaiuscula = true;
                else if (char.IsLower(c)) temMinuscula = true;
                else if (!char.IsDigit(c)) temEspecial = true;
            }
            if (!temMaiuscula || !temMinuscula || !temEspecial)
                return "Senha deve ter: 1 maiúscula, 1 minúscula e 1 caractere especial!";

            return null;
        }

        // Prefixo "OK:" indica sucesso
        public static string Registrar(string username, string senha, string confirma)
        {
            if (string.IsNullOrWhiteSpace(username))
                return "Username não pode ser vazio!";
            if (username.Contains(':') || username.Contains(' '))
                return "Username inválido! Não use ':' ou espaços.";

            string erro = VerificarSenha(senha, username);
            if (erro != null) return erro;

            if (senha != confirma)
                return "As senhas não coincidem!";

            string conteudo = File.Exists(Arquivo)
                ? File.ReadAllText(Arquivo, Encoding.UTF8)
                : string.Empty;

            foreach (string linha in conteudo.Split('\n'))
                if (linha.StartsWith(username + ":", StringComparison.Ordinal))
                    return "Usuário já existe!";

            try
            {
                File.AppendAllText(Arquivo, username + ":" + Hashear(senha) + "\n", Encoding.UTF8);
                return "OK:Cadastro realizado com sucesso!";
            }
            catch
            {
                return "Erro ao salvar o cadastro.";
            }
        }

        public static string Logar(string username, string senha)
        {
            string conteudo = File.Exists(Arquivo)
                ? File.ReadAllText(Arquivo, Encoding.UTF8)
                : string.Empty;

            if (conteudo.IndexOf(username + ":" + Hashear(senha), StringComparison.Ordinal) >= 0)
                return "OK:Boas-vindas, " + username + "!";

            return "Usuário ou senha incorretos!";
        }

        public static string AlterarSenha(string username, string senhaAtual, string novaSenha)
        {
            string conteudo = File.Exists(Arquivo)
                ? File.ReadAllText(Arquivo, Encoding.UTF8)
                : string.Empty;

            string entradaAntiga = username + ":" + Hashear(senhaAtual);
            int idx = conteudo.IndexOf(entradaAntiga, StringComparison.Ordinal);

            if (idx < 0)
                return "Usuário ou senha atual incorretos!";

            string erro = VerificarSenha(novaSenha, username);
            if (erro != null) return erro;

            string entradaNova = username + ":" + Hashear(novaSenha);
            conteudo = conteudo.Substring(0, idx)
                     + entradaNova
                     + conteudo.Substring(idx + entradaAntiga.Length);

            File.WriteAllText(Arquivo, conteudo, Encoding.UTF8);
            return "OK:Senha alterada com sucesso!";
        }
    }

    // ─── Formulário principal ─────────────────────────────────────────────────

    class MainForm : Form
    {
        public MainForm()
        {
            Text = "gsd1 — Gerenciador de Usuários";
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            AutoScroll = false;
            ClientSize = new Size(780, 310);

            // ── Campos ──────────────────────────────────────────────────────

            // Registrar
            var txtRegUser = new TextBox { Width = 160 };
            var txtRegSenha = new TextBox { Width = 160, UseSystemPasswordChar = true };
            var txtRegConf = new TextBox { Width = 160, UseSystemPasswordChar = true };
            var lblRegMsg = new Label { Width = 220, Height = 34, Font = new Font("Segoe UI", 8.5f) };

            // Login
            var txtLogUser = new TextBox { Width = 160 };
            var txtLogSenha = new TextBox { Width = 160, UseSystemPasswordChar = true };
            var lblLogMsg = new Label { Width = 220, Height = 34, Font = new Font("Segoe UI", 8.5f) };

            // Alterar
            var txtAltUser = new TextBox { Width = 160 };
            var txtAltAtual = new TextBox { Width = 160, UseSystemPasswordChar = true };
            var txtAltNova = new TextBox { Width = 160, UseSystemPasswordChar = true };
            var lblAltMsg = new Label { Width = 220, Height = 34, Font = new Font("Segoe UI", 8.5f) };

            // ── Seções (GroupBoxes) ──────────────────────────────────────────

            var gbReg = CriarGrupo("Registrar", 16, 16, 236, 270);
            var gbLog = CriarGrupo("Entrar", 268, 16, 236, 220);
            var gbAlt = CriarGrupo("Alterar Senha", 520, 16, 244, 270);

            // ── Preenche Registrar ───────────────────────────────────────────
            AdicionarCampo(gbReg, "Username:", txtRegUser, 20);
            AdicionarCampo(gbReg, "Senha:", txtRegSenha, 54);
            AdicionarCampo(gbReg, "Confirmar:", txtRegConf, 88);

            var lblHintReg = new Label
            {
                Text = "Mín 10 chars, 1 maiúscula,\n1 minúscula, 1 especial",
                Left = 10,
                Top = 120,
                Width = 214,
                Height = 34,
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.Gray
            };
            gbReg.Controls.Add(lblHintReg);

            var btnReg = CriarBotao("Registrar", 10, 160, 214);
            gbReg.Controls.Add(btnReg);

            lblRegMsg.Left = 10; lblRegMsg.Top = 196;
            gbReg.Controls.Add(lblRegMsg);

            btnReg.Click += (s, e) =>
            {
                string u = txtRegUser.Text.Trim().ToLowerInvariant();
                string r = Auth.Registrar(u, txtRegSenha.Text, txtRegConf.Text);
                bool ok = r.StartsWith("OK:");
                Mensagem(lblRegMsg, ok ? r.Substring(3) : r, ok);
                if (ok) { txtRegUser.Clear(); txtRegSenha.Clear(); txtRegConf.Clear(); }
            };

            // ── Preenche Login ───────────────────────────────────────────────
            AdicionarCampo(gbLog, "Username:", txtLogUser, 20);
            AdicionarCampo(gbLog, "Senha:", txtLogSenha, 54);

            var btnLog = CriarBotao("Entrar", 10, 90, 214);
            gbLog.Controls.Add(btnLog);

            lblLogMsg.Left = 10; lblLogMsg.Top = 126;
            gbLog.Controls.Add(lblLogMsg);

            btnLog.Click += (s, e) =>
            {
                string u = txtLogUser.Text.Trim().ToLowerInvariant();
                string r = Auth.Logar(u, txtLogSenha.Text);
                bool ok = r.StartsWith("OK:");
                Mensagem(lblLogMsg, ok ? r.Substring(3) : r, ok);
                if (ok) { txtLogUser.Clear(); txtLogSenha.Clear(); }
            };

            // ── Preenche Alterar ─────────────────────────────────────────────
            AdicionarCampo(gbAlt, "Username:", txtAltUser, 20);
            AdicionarCampo(gbAlt, "Senha atual:", txtAltAtual, 54);
            AdicionarCampo(gbAlt, "Nova senha:", txtAltNova, 88);

            var lblHintAlt = new Label
            {
                Text = "Mín 10 chars, 1 maiúscula,\n1 minúscula, 1 especial",
                Left = 10,
                Top = 120,
                Width = 222,
                Height = 34,
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.Gray
            };
            gbAlt.Controls.Add(lblHintAlt);

            var btnAlt = CriarBotao("Alterar Senha", 10, 160, 222);
            gbAlt.Controls.Add(btnAlt);

            lblAltMsg.Left = 10; lblAltMsg.Top = 196;
            gbAlt.Controls.Add(lblAltMsg);

            btnAlt.Click += (s, e) =>
            {
                string u = txtAltUser.Text.Trim().ToLowerInvariant();
                string r = Auth.AlterarSenha(u, txtAltAtual.Text, txtAltNova.Text);
                bool ok = r.StartsWith("OK:");
                Mensagem(lblAltMsg, ok ? r.Substring(3) : r, ok);
                if (ok) { txtAltUser.Clear(); txtAltAtual.Clear(); txtAltNova.Clear(); }
            };

            // ── Rodapé com caminho do arquivo ────────────────────────────────
            var lblArquivo = new Label
            {
                Text = "Arquivo: " + Path.GetFullPath(Auth.Arquivo),
                Left = 12,
                Top = 292,
                Width = 756,
                Height = 16,
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.Gray
            };

            Controls.Add(gbReg);
            Controls.Add(gbLog);
            Controls.Add(gbAlt);
            Controls.Add(lblArquivo);
        }

        // ── Helpers de layout ─────────────────────────────────────────────────

        static GroupBox CriarGrupo(string titulo, int left, int top, int width, int height)
        {
            return new GroupBox
            {
                Text = titulo,
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
        }

        static void AdicionarCampo(GroupBox grupo, string rotulo, TextBox tb, int top)
        {
            var lbl = new Label
            {
                Text = rotulo,
                Left = 10,
                Top = top + 2,
                Width = 76,
                Height = 18,
                Font = new Font("Segoe UI", 9f),
                TextAlign = ContentAlignment.MiddleRight
            };
            tb.Left = 90;
            tb.Top = top;
            tb.Font = new Font("Segoe UI", 9f);
            grupo.Controls.Add(lbl);
            grupo.Controls.Add(tb);
        }

        static Button CriarBotao(string texto, int left, int top, int width)
        {
            return new Button
            {
                Text = texto,
                Left = left,
                Top = top,
                Width = width,
                Height = 26,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
        }

        static void Mensagem(Label lbl, string msg, bool sucesso)
        {
            lbl.Text = msg;
            lbl.ForeColor = sucesso ? Color.DarkGreen : Color.Firebrick;
        }
    }
}