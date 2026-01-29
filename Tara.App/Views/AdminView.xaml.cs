using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class AdminView : UserControl
    {
        private ISqliteRepository? _repo;
        private readonly string _appFolder;

        public AdminView()
        {
            InitializeComponent();
            _appFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tara");
            Directory.CreateDirectory(_appFolder);
            Loaded += AdminView_Loaded;
        }

        private void AdminView_Loaded(object? sender, RoutedEventArgs e)
        {
            if (_repo != null) return;
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository;
            if (_repo == null)
            {
                IsEnabled = false;
                return;
            }
            IsEnabled = true;
            LoadProperty();
            LoadCategories();
            LoadUsers();
        }

        private void LoadProperty()
        {
            if (_repo == null) return;
            if (TxtPropertyName != null) TxtPropertyName.Text = _repo.GetPropertyName() ?? string.Empty;
            if (TxtBrandColors != null) TxtBrandColors.Text = _repo.GetAppSetting("BrandColors") ?? string.Empty;
            if (TxtLogoPath != null) TxtLogoPath.Text = _repo.GetAppSetting("LogoPath") ?? string.Empty;
            if (TxtBackgroundPath != null) TxtBackgroundPath.Text = _repo.GetAppSetting("BackgroundPath") ?? string.Empty;
            if (TxtAddress != null) TxtAddress.Text = _repo.GetAppSetting("Address") ?? string.Empty;
            if (TxtPhones != null) TxtPhones.Text = _repo.GetAppSetting("Phones") ?? string.Empty;
            if (TxtEmail != null) TxtEmail.Text = _repo.GetAppSetting("Email") ?? string.Empty;
            if (TxtWebsite != null) TxtWebsite.Text = _repo.GetAppSetting("Website") ?? string.Empty;
            // footer settings
            if (TxtFooterTop != null) TxtFooterTop.Text = _repo.GetAppSetting("InvoiceFooterTop") ?? "Payments on accommodation are non-refundable";
            if (TxtFooterText != null) TxtFooterText.Text = _repo.GetAppSetting("InvoiceFooterText") ?? "Thank you for choosing " + (_repo.GetPropertyName() ?? "[put Hotel Name here]") + ". We look forward to welcoming you and making your stay memorable";
            // load preferred currency
            try
            {
                var cur = _repo.GetAppSetting("PreferredCurrency");
                if (!string.IsNullOrEmpty(cur) && CbCurrency != null)
                {
                    foreach (var it in CbCurrency.Items)
                    {
                        if (it is System.Windows.Controls.ComboBoxItem cbi && (cbi.Tag?.ToString() ?? string.Empty) == cur)
                        {
                            CbCurrency.SelectedItem = cbi; break;
                        }
                    }
                }
            }
            catch { }
            // load previews
            SetImagePreview(ImgLogoPreview, TxtLogoPath?.Text);
            SetImagePreview(ImgBackgroundPreview, TxtBackgroundPath?.Text);
        }

        private void LoadCategories()
        {
            if (_repo == null) return;
            LbCategories.Items.Clear();
            try
            {
                foreach (var c in _repo.GetRoomCategories())
                {
                    // add the model so SelectionChanged can use the object directly
                    LbCategories.Items.Add(c);
                }
            }
            catch
            {
                // schema mismatch or read error — leave list empty
                LbCategories.Items.Clear();
            }
        }

        private void BtnBrowseLogo_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*" };
            if (dlg.ShowDialog() == true)
            {
                var dest = Path.Combine(_appFolder, Path.GetFileName(dlg.FileName));
                try
                {
                    File.Copy(dlg.FileName, dest, true);
                    if (TxtLogoPath != null) TxtLogoPath.Text = dest;
                    SetImagePreview(ImgLogoPreview, dest);
                }
                catch (Exception ex) { MessageBox.Show("Copy failed: " + ex.Message); }
            }
        }

        private void BtnBrowseBackground_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*" };
            if (dlg.ShowDialog() == true)
            {
                var dest = Path.Combine(_appFolder, Path.GetFileName(dlg.FileName));
                try
                {
                    File.Copy(dlg.FileName, dest, true);
                    if (TxtBackgroundPath != null) TxtBackgroundPath.Text = dest;
                    SetImagePreview(ImgBackgroundPreview, dest);
                }
                catch (Exception ex) { MessageBox.Show("Copy failed: " + ex.Message); }
            }
        }

        private void SetImagePreview(System.Windows.Controls.Image img, string? path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    img.Source = null;
                    return;
                }
                var bi = new System.Windows.Media.Imaging.BitmapImage();
                bi.BeginInit();
                bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(path);
                bi.EndInit();
                img.Source = bi;
            }
            catch
            {
                img.Source = null;
            }
        }

        private void BtnSaveProperty_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                _repo.UpdatePropertyName(TxtPropertyName?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("BrandColors", TxtBrandColors?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("LogoPath", TxtLogoPath?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("BackgroundPath", TxtBackgroundPath?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Address", TxtAddress?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Phones", TxtPhones?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Email", TxtEmail?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Website", TxtWebsite?.Text?.Trim() ?? string.Empty);
                // save footer settings
                _repo.SetAppSetting("InvoiceFooterTop", TxtFooterTop?.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("InvoiceFooterText", TxtFooterText?.Text?.Trim() ?? string.Empty);
                // save preferred currency
                try
                {
                    if (CbCurrency != null && CbCurrency.SelectedItem is System.Windows.Controls.ComboBoxItem sel)
                    {
                        _repo.SetAppSetting("PreferredCurrency", sel.Tag?.ToString() ?? string.Empty);
                    }
                }
                catch { }
                // Apply theme immediately after saving BrandColors
                try { Services.ThemeService.ApplyTheme(Path.Combine(_appFolder, "tara.db")); } catch { }

                // Update main window background immediately if background path provided
                try
                {
                    var path = TxtBackgroundPath?.Text?.Trim();
                    if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(path))
                    {
                        var mw = Application.Current?.MainWindow as MainWindow;
                        if (mw != null)
                        {
                            var bi = new System.Windows.Media.Imaging.BitmapImage();
                            bi.BeginInit();
                            bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                            bi.UriSource = new Uri(path);
                            bi.EndInit();
                            mw.Background = new System.Windows.Media.ImageBrush(bi) { Stretch = System.Windows.Media.Stretch.UniformToFill };
                        }
                    }
                }
                catch { }

                // Update main window logo immediately if logo path provided
                try
                {
                    var lpath = TxtLogoPath?.Text?.Trim();
                    if (!string.IsNullOrEmpty(lpath) && System.IO.File.Exists(lpath))
                    {
                        var mw = Application.Current?.MainWindow as MainWindow;
                        if (mw != null)
                        {
                            var bi2 = new System.Windows.Media.Imaging.BitmapImage();
                            bi2.BeginInit();
                            bi2.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                            bi2.UriSource = new Uri(lpath);
                            bi2.EndInit();
                            try { mw.FindName("ImgLogo"); }
                            catch { }
                            try
                            {
                                if (mw != null && mw.Dispatcher != null)
                                {
                                    mw.Dispatcher.Invoke(() =>
                                    {
                                        try
                                        {
                                            var img = mw.FindName("ImgLogo") as System.Windows.Controls.Image;
                                            if (img != null) img.Source = bi2;
                                        }
                                        catch { }

                                        try
                                        {
                                            // refresh RoomsBoardView if present in MainTabControl
                                            var tc = mw.FindName("MainTabControl") as System.Windows.Controls.TabControl;
                                            if (tc != null)
                                            {
                                                foreach (var item in tc.Items)
                                                {
                                                    if (item is System.Windows.Controls.TabItem ti && ti.Content is Views.RoomsBoardView rb)
                                                    {
                                                        try { rb.RefreshAssets(); } catch { }
                                                    }
                                                }
                                            }
                                        }
                                        catch { }
                                    });
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                MessageBox.Show("Property saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save failed: " + ex.Message);
            }
        }

        private void BtnCreateUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                var username = TxtUserName.Text?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(username)) { MessageBox.Show("Enter username."); return; }
                var role = (CbUserRole.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Viewer";
                var pwd = PwdUserPassword.Password ?? string.Empty;
                var id = _repo.CreateUser(username, pwd, role);
                LoadUsers();
                MessageBox.Show("User created.");
            }
            catch (Exception ex) { MessageBox.Show("Create user failed: " + ex.Message); }
        }

        private void BtnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                if (LbUsers.SelectedItem is not Tara.App.Models.User u) { MessageBox.Show("Select user first."); return; }
                var pwd = PwdUserPassword.Password ?? string.Empty;
                if (string.IsNullOrEmpty(pwd)) { MessageBox.Show("Enter new password."); return; }
                _repo.ResetUserPassword(u.Id, pwd);
                MessageBox.Show("Password reset.");
            }
            catch (Exception ex) { MessageBox.Show("Reset failed: " + ex.Message); }
        }

        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                if (LbUsers.SelectedItem is not Tara.App.Models.User u) { MessageBox.Show("Select user first."); return; }
                if (MessageBox.Show($"Delete user {u.Username}?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                _repo.DeleteUser(u.Id);
                LoadUsers();
                MessageBox.Show("User deleted.");
            }
            catch (Exception ex) { MessageBox.Show("Delete failed: " + ex.Message); }
        }

        private void LbUsers_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (LbUsers?.SelectedItem is Tara.App.Models.User u)
            {
                if (TxtUserName != null) TxtUserName.Text = u.Username;
                if (!string.IsNullOrEmpty(u.Role) && CbUserRole != null)
                {
                    foreach (var it in CbUserRole.Items)
                    {
                        if (it is System.Windows.Controls.ComboBoxItem cbi && (cbi.Content?.ToString() ?? string.Empty) == u.Role)
                        {
                            CbUserRole.SelectedItem = cbi; break;
                        }
                    }
                }
            }
        }

        private void LoadUsers()
        {
            if (_repo == null || LbUsers == null) return;
            LbUsers.Items.Clear();
            try
            {
                foreach (var u in _repo.GetUsers()) LbUsers.Items.Add(u);
            }
            catch { }
        }

        private void BtnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                var code = TxtCatCode.Text?.Trim() ?? string.Empty;
                var desc = TxtCatDesc.Text?.Trim() ?? string.Empty;
                if (!decimal.TryParse(TxtCatPrice.Text, out var price)) price = 0m;
                var numbers = (TxtRoomNumbers.Text ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();
                var cid = _repo.AddRoomCategory(code, desc, price);
                if (cid > 0 && numbers.Length > 0) _repo.AddRoomsToCategory(cid, numbers);
                LoadCategories();
                MessageBox.Show("Category added.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Add failed: " + ex.Message);
            }
        }

        private void BtnRefreshCategories_Click(object sender, RoutedEventArgs e)
        {
            LoadCategories();
        }

        private void LbCategories_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LbCategories?.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                if (TxtCatCode != null) TxtCatCode.Text = cat.Code;
                if (TxtCatDesc != null) TxtCatDesc.Text = cat.Description;
                if (TxtCatPrice != null) TxtCatPrice.Text = cat.Price.ToString();
                // load rooms
                if (LbRooms != null)
                {
                    LbRooms.Items.Clear();
                    if (_repo != null)
                    {
                        foreach (var r in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(r);
                    }
                }
            }
        }

        private void BtnEditCategory_Click(object sender, RoutedEventArgs e)
        {
            if (LbCategories.SelectedItem is not Tara.App.Models.RoomCategory cat) { MessageBox.Show("Select a category first."); return; }
            if (!decimal.TryParse(TxtCatPrice.Text ?? string.Empty, out var price)) price = cat.Price;
            if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
            _repo.UpdateRoomCategory(cat.Id, (TxtCatCode.Text ?? string.Empty).Trim(), (TxtCatDesc.Text ?? string.Empty).Trim(), price);
            LoadCategories();
            MessageBox.Show("Category updated.");
        }

        private void BtnDeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (LbCategories.SelectedItem is not Tara.App.Models.RoomCategory cat) { MessageBox.Show("Select a category first."); return; }
            if (MessageBox.Show($"Delete category {cat.Code} and all its rooms?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
            _repo.DeleteRoomCategory(cat.Id);
            LoadCategories();
            MessageBox.Show("Category deleted.");
        }

        private void BtnShowCategoryInfo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("Room categories:");
                foreach (var c in _repo.GetRoomCategories()) sb.AppendLine($"- Id:{c.Id} Code:'{c.Code}' Desc:'{c.Description}' Price:{c.Price}");
                sb.AppendLine();
                sb.AppendLine("Rooms:");
                foreach (var r in _repo.GetRooms()) sb.AppendLine($"- Id:{r.Id} Num:'{r.Number}' CatId:{r.CategoryId} Active:{r.Active}");
                MessageBox.Show(sb.ToString(), "DB Info");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Debug failed: " + ex.Message);
            }
        }

        private void LbRooms_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LbRooms?.SelectedItem is Tara.App.Models.Room r)
            {
                if (TxtEditRoomNumber != null) TxtEditRoomNumber.Text = r.Number;
                if (TxtEditRoomActive != null) TxtEditRoomActive.Text = r.Active ? "1" : "0";
            }
        }

        private void BtnSaveRoom_Click(object sender, RoutedEventArgs e)
        {
            if (LbRooms?.SelectedItem is not Tara.App.Models.Room r) { MessageBox.Show("Select a room first."); return; }
            if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
            var num = (TxtEditRoomNumber?.Text ?? string.Empty).Trim();
            var active = (TxtEditRoomActive?.Text ?? string.Empty).Trim() == "1";
            _repo.UpdateRoom(r.Id, num, null, active);
            // refresh
            if (LbCategories?.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                if (LbRooms != null)
                {
                    LbRooms.Items.Clear();
                    if (_repo != null)
                    {
                        foreach (var rr in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(rr);
                    }
                }
            }
            MessageBox.Show("Room updated.");
        }

        private void BtnDeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            if (LbRooms?.SelectedItem is not Tara.App.Models.Room r) { MessageBox.Show("Select a room first."); return; }
            if (MessageBox.Show($"Delete room {r.Number}?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
            _repo.DeleteRoom(r.Id);
            if (LbCategories?.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                if (LbRooms != null)
                {
                    LbRooms.Items.Clear();
                    foreach (var rr in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(rr);
                }
            }
            MessageBox.Show("Room deleted.");
        }

        private void BtnAddRoomsToCategory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_repo == null) { MessageBox.Show("Repository unavailable."); return; }
                if (LbCategories?.SelectedItem is not Tara.App.Models.RoomCategory cat) { MessageBox.Show("Select a category first."); return; }
                var raw = TxtAddRoomNumbers?.Text ?? string.Empty;
                var numbers = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();
                if (numbers.Length == 0) { MessageBox.Show("Enter room numbers separated by comma or semicolon."); return; }
                _repo.AddRoomsToCategory(cat.Id, numbers);
                // refresh rooms list
                if (LbRooms != null)
                {
                    LbRooms.Items.Clear();
                    foreach (var r in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(r);
                }
                MessageBox.Show("Rooms added to category.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Add rooms failed: " + ex.Message);
            }
        }
    }
}
