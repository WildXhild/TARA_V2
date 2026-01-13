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
        private readonly ISqliteRepository _repo;
        private readonly string _appFolder;

        public AdminView()
        {
            InitializeComponent();
            _repo = (Application.Current?.MainWindow as MainWindow)?.Repository ?? throw new InvalidOperationException("Repository not found");
            _appFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tara");
            Directory.CreateDirectory(_appFolder);
            LoadProperty();
            LoadCategories();
        }

        private void LoadProperty()
        {
            TxtPropertyName.Text = _repo.GetPropertyName() ?? string.Empty;
            TxtBrandColors.Text = _repo.GetAppSetting("BrandColors") ?? string.Empty;
            TxtLogoPath.Text = _repo.GetAppSetting("LogoPath") ?? string.Empty;
            TxtBackgroundPath.Text = _repo.GetAppSetting("BackgroundPath") ?? string.Empty;
            TxtAddress.Text = _repo.GetAppSetting("Address") ?? string.Empty;
            TxtPhones.Text = _repo.GetAppSetting("Phones") ?? string.Empty;
            TxtEmail.Text = _repo.GetAppSetting("Email") ?? string.Empty;
            TxtWebsite.Text = _repo.GetAppSetting("Website") ?? string.Empty;
            // load previews
            SetImagePreview(ImgLogoPreview, TxtLogoPath.Text);
            SetImagePreview(ImgBackgroundPreview, TxtBackgroundPath.Text);
        }

        private void LoadCategories()
        {
            LbCategories.Items.Clear();
            foreach (var c in _repo.GetRoomCategories())
            {
                LbCategories.Items.Add($"{c.Code} - {c.Description} - {c.Price:C}");
            }
        }

        private void BtnBrowseLogo_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*" };
            if (dlg.ShowDialog() == true)
            {
                var dest = Path.Combine(_appFolder, Path.GetFileName(dlg.FileName));
                try { File.Copy(dlg.FileName, dest, true); TxtLogoPath.Text = dest; SetImagePreview(ImgLogoPreview, dest); }
                catch (Exception ex) { MessageBox.Show("Copy failed: " + ex.Message); }
            }
        }

        private void BtnBrowseBackground_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*" };
            if (dlg.ShowDialog() == true)
            {
                var dest = Path.Combine(_appFolder, Path.GetFileName(dlg.FileName));
                try { File.Copy(dlg.FileName, dest, true); TxtBackgroundPath.Text = dest; SetImagePreview(ImgBackgroundPreview, dest); }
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
                _repo.UpdatePropertyName(TxtPropertyName.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("BrandColors", TxtBrandColors.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("LogoPath", TxtLogoPath.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("BackgroundPath", TxtBackgroundPath.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Address", TxtAddress.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Phones", TxtPhones.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Email", TxtEmail.Text?.Trim() ?? string.Empty);
                _repo.SetAppSetting("Website", TxtWebsite.Text?.Trim() ?? string.Empty);
                MessageBox.Show("Property saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save failed: " + ex.Message);
            }
        }

        private void BtnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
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
            if (LbCategories.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                TxtCatCode.Text = cat.Code;
                TxtCatDesc.Text = cat.Description;
                TxtCatPrice.Text = cat.Price.ToString();
                // load rooms
                LbRooms.Items.Clear();
                foreach (var r in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(r);
            }
        }

        private void BtnEditCategory_Click(object sender, RoutedEventArgs e)
        {
            if (LbCategories.SelectedItem is not Tara.App.Models.RoomCategory cat) { MessageBox.Show("Select a category first."); return; }
            if (!decimal.TryParse(TxtCatPrice.Text, out var price)) price = cat.Price;
            _repo.UpdateRoomCategory(cat.Id, TxtCatCode.Text.Trim(), TxtCatDesc.Text.Trim(), price);
            LoadCategories();
            MessageBox.Show("Category updated.");
        }

        private void BtnDeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (LbCategories.SelectedItem is not Tara.App.Models.RoomCategory cat) { MessageBox.Show("Select a category first."); return; }
            if (MessageBox.Show($"Delete category {cat.Code} and all its rooms?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            _repo.DeleteRoomCategory(cat.Id);
            LoadCategories();
            MessageBox.Show("Category deleted.");
        }

        private void LbRooms_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LbRooms.SelectedItem is Tara.App.Models.Room r)
            {
                TxtEditRoomNumber.Text = r.Number;
                TxtEditRoomActive.Text = r.Active ? "1" : "0";
            }
        }

        private void BtnSaveRoom_Click(object sender, RoutedEventArgs e)
        {
            if (LbRooms.SelectedItem is not Tara.App.Models.Room r) { MessageBox.Show("Select a room first."); return; }
            var num = TxtEditRoomNumber.Text.Trim();
            var active = TxtEditRoomActive.Text.Trim() == "1";
            _repo.UpdateRoom(r.Id, num, null, active);
            // refresh
            if (LbCategories.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                LbRooms.Items.Clear();
                foreach (var rr in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(rr);
            }
            MessageBox.Show("Room updated.");
        }

        private void BtnDeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            if (LbRooms.SelectedItem is not Tara.App.Models.Room r) { MessageBox.Show("Select a room first."); return; }
            if (MessageBox.Show($"Delete room {r.Number}?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            _repo.DeleteRoom(r.Id);
            if (LbCategories.SelectedItem is Tara.App.Models.RoomCategory cat)
            {
                LbRooms.Items.Clear();
                foreach (var rr in _repo.GetRoomsByCategory(cat.Id)) LbRooms.Items.Add(rr);
            }
            MessageBox.Show("Room deleted.");
        }
    }
}
