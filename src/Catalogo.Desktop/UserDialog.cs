using System.Windows;
using System.Windows.Controls;

namespace Catalogo.Desktop;
public sealed class UserDialog : Window
{
    private readonly TextBox name = new();
    private readonly PasswordBox password = new();
    private readonly CheckBox status = new() { Content = "Usuário ativo", IsChecked = true, Margin = new Thickness(0, 5, 0, 20) };
    public string UserName => name.Text.Trim();
    public string? Password => password.Password.Length == 0 ? null : password.Password;
    public bool Active => status.IsChecked == true;
    public UserDialog(Usuario? user)
    {
        Title = user == null ? "Novo usuário" : "Editar usuário";
        Width = 440; Height = 460; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(30) };
        Content = panel;
        panel.Children.Add(new TextBlock { Text = Title, FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 23) });
        panel.Children.Add(new TextBlock { Text = "Nome de usuário" }); panel.Children.Add(name);
        panel.Children.Add(new TextBlock { Text = user == null ? "Senha (8 a 128 caracteres)" : "Nova senha (opcional; vazio preserva a atual)" }); panel.Children.Add(password);
        panel.Children.Add(status);
        var error = new TextBlock { Foreground = System.Windows.Media.Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 15) };
        panel.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancelar", IsCancel = true, Background = System.Windows.Media.Brushes.Gray };
        var save = new Button { Content = "Salvar usuário", IsDefault = true };
        save.Click += (_, _) =>
        {
            if (UserName.Length < 2 || UserName.Length > 100 || (user == null && Password == null) || (Password != null && (Password.Length < 8 || Password.Length > 128 || string.IsNullOrWhiteSpace(Password))))
            { error.Text = "Informe nome de 2 a 100 caracteres e senha de 8 a 128 caracteres."; return; }
            DialogResult = true;
        };
        buttons.Children.Add(cancel); buttons.Children.Add(save); panel.Children.Add(buttons);
        if (user != null) { name.Text = user.Nome; status.IsChecked = user.Status; }
        Loaded += (_, _) => name.Focus();
    }
}
