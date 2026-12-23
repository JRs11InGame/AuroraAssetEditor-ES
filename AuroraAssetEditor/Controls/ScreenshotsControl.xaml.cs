//
// 	ScreenshotsControl.xaml.cs
// 	AuroraAssetEditor
//
// 	Created by Swizzy on 10/05/2015
// 	Copyright (c) 2015 Swizzy. All rights reserved.
// 	Traducción al español por JRS11InGame

namespace AuroraAssetEditor.Controls {
    using System;
    using System.ComponentModel;
    using System.Drawing.Imaging;
    using System.IO;
    using System.Linq;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Media.Imaging;
    using Classes;
    using Microsoft.Win32;
    using Image = System.Drawing.Image;
    using Size = System.Drawing.Size;

    /// <summary>
    ///     Lógica de interacción para ScreenshotsControl.xaml
    /// </summary>
    public partial class ScreenshotsControl {
        private readonly MainWindow _main;
        internal bool HavePreview;
        private AuroraAsset.AssetFile _assetFile;
        private Image[] _screenshots;

        public ScreenshotsControl(MainWindow main) {
            InitializeComponent();
            _main = main;
            _assetFile = new AuroraAsset.AssetFile();
            _screenshots = new Image[AuroraAsset.AssetType.ScreenshotEnd - AuroraAsset.AssetType.ScreenshotStart];
            CBox.Items.Clear();
            for(var i = 0; i < _screenshots.Length; i++)
                CBox.Items.Add(new ScreenshotDisplay(i));
            CBox.SelectedIndex = 0;
        }

        public bool HaveScreenshots { get { return _screenshots.Any(t => t != null); } }

        public void Save() {
            var sfd = new SaveFileDialog();
            if(sfd.ShowDialog() != true)
                return;
            Save(sfd.FileName);
        }

        public void Save(string filename) {
            var index = 1;
            foreach(var img in _screenshots.Where(img => img != null)) { // Recorre las capturas añadiéndolas en el orden que el usuario desea y sin interrupciones
                if(!img.Equals(_assetFile.GetScreenshot(index))) // No la reemplaza si ya está donde queremos que esté
                    _assetFile.SetScreenshot(img, index, _main.UseCompression.IsChecked); // Añade la captura con la configuración actual
                index++; // Incrementa el índice para colocar la siguiente imagen en la siguiente ranura
            }
            if(index - 1 < _screenshots.Length) // ¿Tenemos ranuras sin usar?
            {
                for(; index - 1 < _screenshots.Length; index++) // Recorre las ranuras restantes
                    _assetFile.SetScreenshot(null, index, false); // Elimina las ranuras sin usar
            }
            File.WriteAllBytes(filename, _assetFile.FileData);
        }

        public void Reset() {
            SetPreview(null);
            _assetFile = new AuroraAsset.AssetFile();
            _screenshots = new Image[AuroraAsset.AssetType.ScreenshotEnd - AuroraAsset.AssetType.ScreenshotStart];
            CBox.SelectedIndex = 0;
        }

        public void Load(AuroraAsset.AssetFile asset) {
            _assetFile.SetScreenshots(asset);
            Dispatcher.Invoke(new Action(() => {
                                             _screenshots = _assetFile.GetScreenshots();
                                             CBox_SelectionChanged(null, null);
                                         }));
        }

        private void SetPreview(Image img) {
            if(img == null) {
                PreviewImg.Source = new BitmapImage(new Uri("pack://application:,,,/Resources/Placeholders/screenshot.png", UriKind.Absolute));
                HavePreview = false;
                return;
            }
            var bi = new BitmapImage();
            var ms = new MemoryStream();
            img.Save(ms, ImageFormat.Bmp);
            ms.Seek(0, SeekOrigin.Begin);
            bi.BeginInit();
            bi.StreamSource = ms;
            bi.EndInit();
            PreviewImg.Source = bi;
            HavePreview = true;
        }

        public void Load(Image img, bool replace) {
            var index = -1;
            if(replace) {
                var disp = CBox.SelectedItem as ScreenshotDisplay;
                if(disp == null) {
                    for(var i = 0; i < _screenshots.Length; i++) {
                        if(_screenshots[i] != null)
                            continue;
                        index = i;
                        break;
                    }
                }
                else
                    index = disp.Index;
            }
            else {
                for(var i = 0; i < _screenshots.Length; i++) {
                    if(_screenshots[i] != null)
                        continue;
                    index = i;
                    break;
                }
            }
            if(index == -1) {
                MessageBox.Show("No queda espacio para nuevas capturas de pantalla :(", "Sin espacio disponible", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var shouldUseCompression = false;
            Dispatcher.Invoke(new Action(() => shouldUseCompression = _main.UseCompression.IsChecked));
            _assetFile.SetScreenshot(img, index + 1, shouldUseCompression);
            Dispatcher.Invoke(new Action(() => {
                                             _screenshots[index] = img;
                                             SetPreview(img);
                                             CBox.SelectedIndex = index;
                                         }));
        }

        public bool SelectedExists() {
            var disp = CBox.SelectedItem as ScreenshotDisplay;
            if(disp != null)
                return _screenshots[disp.Index] != null; // Si es true, queremos preguntar si añadir una nueva o reemplazar la existente
            return false;
        }

        public bool SpaceLeft() { return _screenshots.Any(t => t == null); }

        private void CBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            var disp = CBox.SelectedItem as ScreenshotDisplay;
            if(disp == null)
                return;
            SetPreview(_screenshots[disp.Index]);
        }

        private void OnDragEnter(object sender, DragEventArgs e) { _main.OnDragEnter(sender, e); }

        private void OnDrop(object sender, DragEventArgs e) { _main.DragDrop(this, e); }

        internal void RemoveScreenshot(object sender, RoutedEventArgs e) { Load(null, true); }

        internal void SaveImageToFileOnClick(object sender, RoutedEventArgs e) {
            var disp = CBox.SelectedItem as ScreenshotDisplay;
            if(disp == null)
                return;
            MainWindow.SaveToFile(_screenshots[disp.Index], "Seleccione dónde guardar la captura de pantalla", string.Format("screenshot{0}.png", disp.Index + 1));
        }

        internal void SelectNewScreenshot(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             var img = _main.LoadImage("Seleccionar nueva captura de pantalla", "screenshot.png", new Size(1000, 562));
                             if(img != null)
                                 Load(img, true);
                         };
            bw.RunWorkerCompleted += (o, args) => _main.BusyIndicator.Visibility = Visibility.Collapsed;
            bw.RunWorkerAsync();
        }

        internal void AddNewScreenshot(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             var imglist = _main.LoadImages("Seleccionar nueva(s) captura(s) de pantalla", "screenshot.png", new Size(1000, 562));
                             if(imglist == null)
                                 return;
                             foreach(var img in imglist)
                                 Load(img, false);
                         };
            bw.RunWorkerCompleted += (o, args) => _main.BusyIndicator.Visibility = Visibility.Collapsed;
            bw.RunWorkerAsync();
        }

        private void OnContextMenuOpening(object sender, ContextMenuEventArgs e) {
            SaveContextMenuItem.IsEnabled = HavePreview;
            RemoveContextMenuItem.IsEnabled = HavePreview;
        }

        public byte[] GetData() { return _assetFile.FileData; }

        private class ScreenshotDisplay {
            private readonly int _index;

            public ScreenshotDisplay(int index) { _index = index; }

            public int Index { get { return _index; } }

            public override string ToString() { return string.Format("Captura de pantalla {0}", _index + 1); }
        }
    }
}