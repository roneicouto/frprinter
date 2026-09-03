namespace AgenteImpressao;

public sealed class TrayApp : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;

    public TrayApp(string versao, string ambiente, int porta, Func<string?> obterImpressoraPadrao, string pastaLogs)
    {
        _menu = new ContextMenuStrip();
        _menu.Items.Add("Status", null, (_, _) =>
        {
            var impressora = obterImpressoraPadrao() ?? "(nenhuma impressora padrão detectada)";
            MessageBox.Show(
                $"FRPrinter\nVersão {versao}\nAmbiente: {ambiente}\nPorta: {porta}\nImpressora padrão: {impressora}",
                "Status",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        });
        _menu.Items.Add("Abrir pasta de logs", null, (_, _) =>
        {
            Directory.CreateDirectory(pastaLogs);
            System.Diagnostics.Process.Start("explorer.exe", pastaLogs);
        });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Sair", null, (_, _) => Application.Exit());

        _notifyIcon = new NotifyIcon
        {
            Icon = CarregarIconeTray(),
            Text = "FRPrinter",
            ContextMenuStrip = _menu,
            Visible = true,
        };
    }

    public void AdicionarBotaoAtualizacao(Action verificar)
    {
        var separadorSair = _menu.Items[_menu.Items.Count - 2]; // separator antes do "Sair"
        var indiceSeparador = _menu.Items.IndexOf(separadorSair);
        _menu.Items.Insert(indiceSeparador, new ToolStripMenuItem("Verificar atualizações", null, (_, _) => verificar()));
    }

    public void MostrarBalao(string titulo, string texto)
    {
        _notifyIcon.BalloonTipTitle = titulo;
        _notifyIcon.BalloonTipText = texto;
        _notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
        _notifyIcon.ShowBalloonTip(5000);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    private static Icon CarregarIconeTray()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var stream = assembly.GetManifestResourceStream("AgenteImpressao.frprinter-tray.ico");
        return stream is not null ? new Icon(stream) : SystemIcons.Application;
    }
}
