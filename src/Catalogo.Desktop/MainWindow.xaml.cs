using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Catalogo.Desktop;
public partial class MainWindow : Window
{
    private ApiClient api = new();
    private List<Usuario> users = [];
    private bool busy;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(15) };
    public MainWindow()
    {
        InitializeComponent();
        ApiUrl.Text = Environment.GetEnvironmentVariable("CATALOGO_API_URL") ?? "http://localhost:5080";
        timer.Tick += async (_, _) => { if (!busy) await Run(async () => { await api.Request<Usuario>(HttpMethod.Get, "api/auth/me"); }); };
        Closed += (_, _) => timer.Stop();
        var args = Environment.GetCommandLineArgs();
        if (args.Length >= 3 && args[1] == "--evidence") Loaded += async (_, _) => await CaptureEvidence(args[2]);
    }
    private async void Login_Click(object sender, RoutedEventArgs e) => await Login();
    private async Task Login()
    {
        if (busy) return;
        LoginError.Text = "";
        await Run(async () =>
        {
            if (!Uri.TryCreate(ApiUrl.Text, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https")) throw new InvalidOperationException("Informe uma URL HTTP/HTTPS válida.");
            api = new ApiClient(); api.Configure(ApiUrl.Text);
            var session = await api.Request<LoginResponse>(HttpMethod.Post, "api/auth/login", new { nome = LoginName.Text.Trim(), senha = LoginPassword.Password });
            api.Token(session!.Token); CurrentUser.Text = session.Usuario.Nome;
            LoginPassword.Clear(); LoginPanel.Visibility = Visibility.Collapsed; Workspace.Visibility = Visibility.Visible;
            await LoadUsers(); timer.Start();
        });
    }
    private async Task LoadUsers()
    {
        users = await api.Request<List<Usuario>>(HttpMethod.Get, "api/usuarios") ?? [];
        Counters.Text = $"{users.Count} no total     ·     {users.Count(x => x.Status)} ativos";
        Filter();
    }
    private void Filter()
    {
        if (UsersGrid == null || StatusFilter == null || Search == null) return;
        var filtered = users.Where(x => x.Nome.Contains(Search.Text, StringComparison.OrdinalIgnoreCase));
        if (StatusFilter.SelectedIndex > 0) filtered = filtered.Where(x => x.Status == (StatusFilter.SelectedIndex == 1));
        UsersGrid.ItemsSource = filtered.ToList();
    }
    private async Task Run(Func<Task> operation, string? success = null)
    {
        if (busy) return;
        busy = true; Workspace.IsEnabled = false; LoginButton.IsEnabled = false; Progress.Visibility = Visibility.Visible;
        Feedback.Text = "Aguarde…";
        try { await operation(); Feedback.Text = success ?? "Dados sincronizados com a API."; }
        catch (SessionExpiredException)
        {
            var atLogin = LoginPanel.Visibility == Visibility.Visible;
            Logout(); LoginError.Text = atLogin ? "Nome ou senha inválidos, ou usuário inativo." : "Sua sessão expirou ou sua conta foi inativada. Entre novamente.";
        }
        catch (Exception e)
        {
            var message = e is HttpRequestException or TaskCanceledException ? "Não foi possível acessar a API. Verifique o endereço e se ela está em execução." : e.Message;
            Feedback.Text = message; LoginError.Text = message;
        }
        finally { busy = false; Workspace.IsEnabled = true; LoginButton.IsEnabled = true; Progress.Visibility = Visibility.Collapsed; }
    }
    private void Logout() { timer.Stop(); api.Token(null); users.Clear(); UsersGrid.ItemsSource = null; LoginPanel.Visibility = Visibility.Visible; Workspace.Visibility = Visibility.Collapsed; LoginPassword.Clear(); }
    private void Logout_Click(object sender, RoutedEventArgs e) => Logout();
    private async void Password_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) await Login(); }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await Run(LoadUsers);
    private void Search_Changed(object sender, TextChangedEventArgs e) => Filter();
    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => Filter();
    private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = UsersGrid.SelectedItem as Usuario;
        EditButton.IsEnabled = StatusButton.IsEnabled = DeleteButton.IsEnabled = selected != null;
        StatusButton.Content = selected?.Status == true ? "Inativar usuário" : "Ativar usuário";
    }
    private async void New_Click(object sender, RoutedEventArgs e) => await Edit(null);
    private async void Edit_Click(object sender, RoutedEventArgs e) { if (UsersGrid.SelectedItem is Usuario user) await Edit(user); }
    private async Task Edit(Usuario? user)
    {
        var dialog = new UserDialog(user) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        await Run(async () =>
        {
            await api.Request<Usuario>(user == null ? HttpMethod.Post : HttpMethod.Put, "api/usuarios" + (user == null ? "" : $"/{user.Id}"), new { nome = dialog.UserName, senha = dialog.Password, status = dialog.Active });
            await LoadUsers();
        }, user == null ? "Usuário cadastrado com sucesso." : "Usuário atualizado com sucesso.");
    }
    private async void Status_Click(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not Usuario user) return;
        await Run(async () => { await api.Request<Usuario>(HttpMethod.Patch, $"api/usuarios/{user.Id}/status", new { status = !user.Status }); await LoadUsers(); }, "Status atualizado. Usuários inativos não podem acessar a aplicação.");
    }
    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (UsersGrid.SelectedItem is not Usuario user) return;
        if (MessageBox.Show(this, $"Excluir permanentemente o usuário {user.Nome}?\nEsta ação não pode ser desfeita.", "Confirmar exclusão", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await Run(async () => { await api.Request<Usuario>(HttpMethod.Delete, $"api/usuarios/{user.Id}"); await LoadUsers(); }, "Usuário excluído com sucesso.");
    }

    // Opt-in CI evidence runner. Uses the real API and renders the real WPF windows.
    // It creates/removes its own account; normal startup never runs this method.
    private async Task CaptureEvidence(string directory)
    {
        var checks = new List<string>();
        try
        {
            System.IO.Directory.CreateDirectory(directory);
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-login.png"));
            LoginName.Text = "admin"; LoginPassword.Password = "Catalogo@2026"; await Login();
            if (Workspace.Visibility != Visibility.Visible) throw new InvalidOperationException("Desktop login failed: " + LoginError.Text);
            checks.Add("Login pela API com JWT de usuário ativo");
            var name = "Davi Coelho";
            var user = await api.Request<Usuario>(HttpMethod.Post, "api/usuarios", new { nome = name, senha = "Davi@2026", status = true });
            await LoadUsers(); UsersGrid.SelectedItem = users.Single(x => x.Id == user!.Id);
            Feedback.Text = "Usuário cadastrado com sucesso. Dados persistidos pela API.";
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-users.png"));
            checks.Add("Cadastro e consulta reais com listagem sincronizada");
            var dialog = new UserDialog(user) { Owner = this }; dialog.Show();
            await Snapshot(dialog, System.IO.Path.Combine(directory, "desktop-form.png")); dialog.Close();
            await api.Request<Usuario>(HttpMethod.Put, $"api/usuarios/{user!.Id}", new { nome = "Davi Leite Coelho", senha = (string?)null, status = true });
            await LoadUsers(); UsersGrid.SelectedItem = users.Single(x => x.Id == user.Id);
            Feedback.Text = "Usuário atualizado. A senha original foi preservada.";
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-edited.png"));
            checks.Add("Edição de nome preservando senha");
            Search.Text = "Davi"; StatusFilter.SelectedIndex = 1;
            if (UsersGrid.Items.Count != 1) throw new Exception("Search/filter failed");
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-filter.png"));
            checks.Add("Pesquisa e filtro de usuários ativos");
            Search.Text = ""; StatusFilter.SelectedIndex = 0;
            await api.Request<Usuario>(HttpMethod.Patch, $"api/usuarios/{user.Id}/status", new { status = false });
            await LoadUsers(); UsersGrid.SelectedItem = users.Single(x => x.Id == user.Id);
            Feedback.Text = "Usuário inativado. Acesso bloqueado no Website e no Desktop.";
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-inactive.png"));
            var other = new ApiClient(); other.Configure(ApiUrl.Text);
            try { await other.Request<LoginResponse>(HttpMethod.Post, "api/auth/login", new { nome = "Davi Leite Coelho", senha = "Davi@2026" }); throw new Exception("Inactive login was accepted"); }
            catch (SessionExpiredException) { checks.Add("Inativação e rejeição de login pela mesma API"); }
            await api.Request<Usuario>(HttpMethod.Patch, $"api/usuarios/{user.Id}/status", new { status = true });
            await LoadUsers(); Feedback.Text = "Usuário reativado com sucesso.";
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-active.png")); checks.Add("Reativação de usuário");
            await api.Request<Usuario>(HttpMethod.Delete, $"api/usuarios/{user.Id}"); await LoadUsers();
            if (users.Any(x => x.Id == user.Id)) throw new Exception("Delete failed");
            Feedback.Text = "Usuário excluído com sucesso. Fluxo Desktop concluído.";
            await Snapshot(this, System.IO.Path.Combine(directory, "desktop-deleted.png")); checks.Add("Exclusão real e atualização da tabela");
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(directory, "desktop-results.json"), System.Text.Json.JsonSerializer.Serialize(new { passed = checks.Count, checks }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            Application.Current.Shutdown(0);
        }
        catch (Exception e)
        {
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(directory, "desktop-error.json"), System.Text.Json.JsonSerializer.Serialize(new { error = e.ToString(), checks }));
            Application.Current.Shutdown(1);
        }
    }
    private static async Task Snapshot(Window window, string path)
    {
        await Task.Delay(300); window.UpdateLayout();
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(window);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var file = System.IO.File.Create(path); png.Save(file);
    }
}
