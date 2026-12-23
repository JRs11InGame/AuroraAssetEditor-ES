//
// 	MainWindow.xaml.cs
// 	AuroraAssetEditor
//
// 	Created by Swizzy on 08/05/2015
// 	Copyright (c) 2015 Swizzy. All rights reserved.
// 	Traducción al español por JRS11InGame
//

namespace AuroraAssetEditor {
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Drawing;
    using System.Drawing.Imaging;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Windows;
    using System.Windows.Controls;
    using Classes;
    using Controls;
    using Microsoft.Win32;
    using Ookii.Dialogs.Wpf;
    using Image = System.Drawing.Image;
    using Size = System.Drawing.Size;

    /// <summary>
    ///     Lógica de interacción para MainWindow.xaml
    /// </summary>
    public partial class MainWindow {
        private const string AssetFileFilter =
            "Archivo de recurso de portada/boxart (nombre predeterminado) (GC*.asset)|GC*.asset|Archivo de recurso de fondo (nombre predeterminado) (BK*.asset)|BK*.asset|Archivo de recurso de icono/banner (nombre predeterminado) (GL*.asset)|GL*.asset|Archivo de recurso de capturas de pantalla (nombre predeterminado) (SS*.asset)|SS*.asset|Archivos de recurso de Aurora (*.asset)|*.asset|Archivos de recursos de FSD (*.assets)|*.assets|Todos los archivos(*)|*";

        private const string ImageFileFilter =
            "Todas las imágenes compatibles|*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff;|BMP (*.bmp)|*.bmp|JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|GIF (*.gif)|*.gif|TIFF (*.tif;*.tiff)|*.tiff;*.tif|PNG (*.png)|*.png|Todos los archivos|*";

        private readonly BackgroundControl _background;
        private readonly MenuItem[] _backgroundMenu;
        private readonly BoxartControl _boxart;
        private readonly MenuItem[] _boxartMenu;
        private readonly IconBannerControl _iconBanner;
        private readonly UIElement[] _iconBannerMenu;
        private readonly ScreenshotsControl _screenshots;
        private readonly MenuItem[] _screenshotsMenu;

        public MainWindow(IEnumerable<string> args) {
            InitializeComponent();
            var ver = Assembly.GetAssembly(typeof(MainWindow)).GetName().Version;
            Title = string.Format(Title, ver.Major, ver.Minor);
            Icon = App.WpfIcon;

            #region Portada

            _boxart = new BoxartControl(this);
            BoxartTab.Content = _boxart;
            _boxartMenu = new[] {
                                    new MenuItem {
                                                     Header = "Guardar portada en archivo"
                                                 },
                                    new MenuItem {
                                                     Header = "Seleccionar nueva portada"
                                                 }
                                };
            _boxartMenu[0].Click += _boxart.SaveImageToFileOnClick;
            _boxartMenu[1].Click += _boxart.SelectNewCover;

            #endregion

            #region Fondo

            _background = new BackgroundControl(this);
            BackgroundTab.Content = _background;
            _backgroundMenu = new[] {
                                        new MenuItem {
                                                         Header = "Guardar fondo en archivo"
                                                     },
                                        new MenuItem {
                                                         Header = "Seleccionar nuevo fondo"
                                                     }
                                    };
            _backgroundMenu[0].Click += _background.SaveImageToFileOnClick;
            _backgroundMenu[1].Click += _background.SelectNewBackground;

            #endregion

            #region Icono y Banner

            _iconBanner = new IconBannerControl(this);
            IconBannerTab.Content = _iconBanner;
            _iconBannerMenu = new UIElement[] {
                                                  new MenuItem {
                                                                   Header = "Guardar icono en archivo"
                                                               },
                                                  new MenuItem {
                                                                   Header = "Seleccionar nuevo icono"
                                                               },
                                                  new Separator(),
                                                  new MenuItem {
                                                                   Header = "Guardar banner en archivo"
                                                               },
                                                  new MenuItem {
                                                                   Header = "Seleccionar nuevo banner"
                                                               }
                                              };
            ((MenuItem)_iconBannerMenu[0]).Click += _iconBanner.SaveIconToFileOnClick;
            ((MenuItem)_iconBannerMenu[1]).Click += _iconBanner.SelectNewIcon;
            ((MenuItem)_iconBannerMenu[3]).Click += _iconBanner.SaveBannerToFileOnClick;
            ((MenuItem)_iconBannerMenu[4]).Click += _iconBanner.SelectNewBanner;

            #endregion

            #region Capturas de pantalla

            _screenshots = new ScreenshotsControl(this);
            ScreenshotsTab.Content = _screenshots;
            _screenshotsMenu = new[] {
                                         new MenuItem {
                                                          Header = "Guardar captura de pantalla en archivo"
                                                      },
                                         new MenuItem {
                                                          Header = "Reemplazar captura de pantalla"
                                                      },
                                         new MenuItem {
                                                          Header = "Añadir nueva(s) captura(s) de pantalla"
                                                      },
                                         new MenuItem {
                                                          Header = "Eliminar captura de pantalla"
                                                      }
                                     };
            _screenshotsMenu[0].Click += _screenshots.SaveImageToFileOnClick;
            _screenshotsMenu[1].Click += _screenshots.SelectNewScreenshot;
            _screenshotsMenu[2].Click += _screenshots.AddNewScreenshot;
            _screenshotsMenu[3].Click += _screenshots.RemoveScreenshot;

            #endregion

            OnlineAssetsTab.Content = new OnlineAssetsControl(this, _boxart, _background, _iconBanner, _screenshots);
            FtpAssetsTab.Content = new FtpAssetsControl(this, _boxart, _background, _iconBanner, _screenshots);

            var bw = new BackgroundWorker();
            bw.DoWork += (sender, e) => {
                             foreach(var arg in args.Where(File.Exists)) {
                                 if(VerifyAuroraMagic(arg))
                                     LoadAuroraAsset(arg);
                                 else
                                     LoadFsdAsset(arg);
                             }
                         };
            bw.RunWorkerCompleted += (sender, e) => BusyIndicator.Visibility = Visibility.Collapsed;
            if(!args.Any())
                return;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        internal static void SaveError(Exception ex) { File.AppendAllText("error.log", string.Format("[{0}]:{2}{1}{2}", DateTime.Now, ex, Environment.NewLine)); }

        private static void SaveFileError(string file, Exception ex) {
            SaveError(ex);
            MessageBox.Show(string.Format("ERROR: Hubo un error al intentar procesar {0}{1}Consulte Error.log para obtener más información", file, Environment.NewLine), "ERROR", MessageBoxButton.OK,
                            MessageBoxImage.Error);
        }

        private void LoadAuroraAsset(string filename) {
            try {
                var asset = new AuroraAsset.AssetFile(File.ReadAllBytes(filename));
                if(asset.HasBoxArt) {
                    _boxart.Load(asset);
                    Dispatcher.Invoke(new Action(() => BoxartTab.IsSelected = true));
                }
                else if(asset.HasBackground) {
                    _background.Load(asset);
                    Dispatcher.Invoke(new Action(() => BackgroundTab.IsSelected = true));
                }
                else if(asset.HasScreenshots) {
                    _screenshots.Load(asset);
                    Dispatcher.Invoke(new Action(() => ScreenshotsTab.IsSelected = true));
                }
                else if(asset.HasIconBanner) {
                    _iconBanner.Load(asset);
                    Dispatcher.Invoke(new Action(() => IconBannerTab.IsSelected = true));
                }
                else
                    MessageBox.Show(string.Format("ERROR: {0} no contiene ningún recurso", filename), "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch(Exception ex) {
                SaveError(ex);
                MessageBox.Show(string.Format("ERROR: Al procesar {0}{1}{2}{1}Consulte error.log para obtener más detalles sobre este error", filename, Environment.NewLine, ex.Message), "ERROR",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFsdAsset(string filename) {
            try {
                var asset = new FsdAsset(File.ReadAllBytes(filename));
                var img = asset.GetBoxart();
                if(img != null) {
                    _boxart.Load(img);
                    Dispatcher.Invoke(new Action(() => BoxartTab.IsSelected = true));
                }
                img = asset.GetBackground();
                if(img != null) {
                    _background.Load(img);
                    Dispatcher.Invoke(new Action(() => BackgroundTab.IsSelected = true));
                }
                img = asset.GetIcon();
                if(img != null) {
                    _iconBanner.Load(img, true);
                    Dispatcher.Invoke(new Action(() => IconBannerTab.IsSelected = true));
                }
                img = asset.GetBanner();
                if(img != null) {
                    _iconBanner.Load(img, false);
                    Dispatcher.Invoke(new Action(() => IconBannerTab.IsSelected = true));
                }
                var screenshots = asset.GetScreenshots();
                if(screenshots.Length > 0) {
                    foreach(var ss in screenshots) {
                        if(_screenshots.SpaceLeft())
                            _screenshots.Load(ss, false);
                        else {
                            MessageBox.Show("ERROR: No hay suficiente espacio para todas las capturas de pantalla; borre las capturas actuales y vuelva a cargar el recurso FSD...", "ERROR", MessageBoxButton.OK,
                                            MessageBoxImage.Error);
                            return;
                        }
                    }
                    Dispatcher.Invoke(new Action(() => ScreenshotsTab.IsSelected = true));
                }
                else
                    MessageBox.Show(string.Format("ERROR: {0} no contiene ningún recurso", filename), "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch(Exception ex) {
                SaveError(ex);
                MessageBox.Show(string.Format("ERROR: Al procesar {0}{1}{2}{1}Consulte error.log para obtener más detalles sobre este error", filename, Environment.NewLine, ex.Message), "ERROR",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAssetOnClick(object sender, RoutedEventArgs e) {
            var ofd = new OpenFileDialog {
                                             Title = "Seleccionar recurso(s) para cargar",
                                             Filter = AssetFileFilter,
                                             FilterIndex = 5,
                                             Multiselect = true
                                         };
            if(ofd.ShowDialog() != true)
                return;
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             foreach(var fileName in ofd.FileNames) {
                                 if(VerifyAuroraMagic(fileName))
                                     LoadAuroraAsset(fileName);
                                 else
                                     LoadFsdAsset(fileName);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            bw.RunWorkerAsync();
        }

        private static bool VerifyAuroraMagic(string fileName) {
            using(var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                using(var br = new BinaryReader(stream))
                    return br.ReadUInt32() == 0x41455852; /* RXEA en formato LittleEndian */
            }
        }

        private void CreateNewOnClick(object sender, RoutedEventArgs e) {
            _boxart.Reset();
            _background.Reset();
            _screenshots.Reset();
            _iconBanner.Reset();
        }

        private void SaveBoxartOnClick(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 _boxart.Save();
                             }
                             catch(Exception ex) {
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void SaveBackgroundOnClick(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 _background.Save();
                             }
                             catch(Exception ex) {
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void SaveScreenshotsOnClick(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 _screenshots.Save();
                             }
                             catch(Exception ex) {
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void SaveIconBannerOnClick(object sender, RoutedEventArgs e) {
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 _iconBanner.Save();
                             }
                             catch(Exception ex) {
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void ExitOnClick(object sender, RoutedEventArgs e) { Close(); }

        internal void OnDragEnter(object sender, DragEventArgs e) {
            if(e.Data.GetDataPresent(DataFormats.FileDrop) && (e.AllowedEffects & DragDropEffects.Copy) == DragDropEffects.Copy)
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None; // Ignorar este
        }

        private Image GetImage(string filename, Size newSize) {
            try {
                var shouldResize = false;
                Dispatcher.Invoke(new Action(() => shouldResize = AutoResizeImages.IsChecked));
                var ms = new MemoryStream(File.ReadAllBytes(filename));
                var img = Image.FromStream(ms);
                if(!img.Size.Equals(newSize) && shouldResize) {
                    //TODO: Añadir opción para respetar la relación de aspecto
                    img = new Bitmap(img, newSize);
                }
                return img;
            }
            catch(Exception ex) {
                SaveFileError(filename, ex);
                return null;
            }
        }

        internal void DragDrop(UIElement sender, DragEventArgs e) {
            if(!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             var askScreenshot = true;
                             foreach(var t in files) {
                                 if(VerifyAuroraMagic(t))
                                     LoadAuroraAsset(t);
                                 else if(VerifyFsdMagic(t))
                                     LoadFsdAsset(t);
                                 else if(Equals(sender, _boxart))
                                     _boxart.Load(GetImage(t, new Size(900, 600)));
                                 else if(Equals(sender, _background))
                                     _background.Load(GetImage(t, new Size(1280, 720)));
                                 else if(Equals(sender, _screenshots)) {
                                     if(askScreenshot && _screenshots.SelectedExists()) { // ¿Tenemos una captura de pantalla seleccionada?
                                         var res = MessageBox.Show(string.Format("¿Desea reemplazar la captura de pantalla actual por {0}?", t), "¿Reemplazar captura de pantalla?", MessageBoxButton.YesNoCancel,
                                                                   MessageBoxImage.Question, MessageBoxResult.Cancel);
                                         if(res == MessageBoxResult.Yes) {
                                             _screenshots.Load(GetImage(t, new Size(1000, 562)), true); // Queremos reemplazarla
                                             askScreenshot = false;
                                         }
                                         else if(res == MessageBoxResult.No && _screenshots.SpaceLeft()) // ¿Tenemos espacio para otra captura de pantalla?
                                             _screenshots.Load(GetImage(t, new Size(1000, 562)), false);
                                     }
                                     else if(_screenshots.SpaceLeft()) {
                                         askScreenshot = false; // El usuario probablemente quiere añadir las portadas restantes...
                                         _screenshots.Load(GetImage(t, new Size(1000, 562)), true);
                                     }
                                     else
                                         MessageBox.Show("No queda espacio para nuevas capturas de pantalla :(", "Sin espacio disponible", MessageBoxButton.OK, MessageBoxImage.Error);
                                 }
                                 else if(Equals(sender, _iconBanner)) {
                                     var res = MessageBox.Show(string.Format("¿{0} es un icono? (Si selecciona No, se asumirá que es un banner)", t), "¿Es un icono?", MessageBoxButton.YesNoCancel,
                                                               MessageBoxImage.Question, MessageBoxResult.Cancel);
                                     switch(res) {
                                         case MessageBoxResult.Yes:
                                             _iconBanner.Load(GetImage(t, new Size(64, 64)), true);
                                             break;
                                         case MessageBoxResult.No:
                                             _iconBanner.Load(GetImage(t, new Size(420, 96)), false);
                                             break;
                                     }
                                 }
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => { BusyIndicator.Visibility = Visibility.Collapsed; };
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private static bool VerifyFsdMagic(string fileName) {
            using(var stream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                using(var br = new BinaryReader(stream))
                    return br.ReadUInt32() == 0x41445346; /* FSDA en formato LittleEndian */
            }
        }

        internal static void SaveToFile(Image img, string title, string defaultFilename) {
            var sfd = new SaveFileDialog {
                                             Title = title,
                                             FileName = defaultFilename,
                                             Filter = ImageFileFilter
                                         };
            if(sfd.ShowDialog() != true)
                return;
            var fmt = ImageFormat.Png;
            var extension = Path.GetExtension(sfd.FileName);
            if(extension != null) {
                switch(extension.ToLower()) {
                    case ".png":
                        break; // ya es nuestro valor predeterminado
                    case ".jpg":
                    case ".jpeg":
                        fmt = ImageFormat.Jpeg;
                        break;
                    case ".bmp":
                        fmt = ImageFormat.Bmp;
                        break;
                    case ".tif":
                    case ".tiff":
                        fmt = ImageFormat.Tiff;
                        break;
                    case ".gif":
                        fmt = ImageFormat.Gif;
                        break;
                }
            }
            using(var ms = new MemoryStream()) {
                img.Save(ms, fmt);
                File.WriteAllBytes(sfd.FileName, ms.ToArray());
            }
        }

        public Image LoadImage(string title, string defaultFilename, Size newSize) {
            var ofd = new OpenFileDialog {
                                             Title = title,
                                             FileName = defaultFilename,
                                             Filter = ImageFileFilter
                                         };
            return ofd.ShowDialog() != true ? null : (GetImage(ofd.FileName, newSize));
        }

        public IEnumerable<Image> LoadImages(string title, string defaultFilename, Size newSize) {
            var ofd = new OpenFileDialog {
                                             Title = title,
                                             FileName = defaultFilename,
                                             Filter = ImageFileFilter,
                                             Multiselect = true
                                         };
            return ofd.ShowDialog() != true ? null : ofd.FileNames.Select(fileName => GetImage(fileName, newSize));
        }

        private void TabChanged(object sender, SelectionChangedEventArgs e) {
            if(BoxartTab.IsSelected)
                EditMenu.ItemsSource = _boxartMenu;
            else if(BackgroundTab.IsSelected)
                EditMenu.ItemsSource = _backgroundMenu;
            else if(IconBannerTab.IsSelected)
                EditMenu.ItemsSource = _iconBannerMenu;
            else if(ScreenshotsTab.IsSelected)
                EditMenu.ItemsSource = _screenshotsMenu;
            else
                EditMenu.ItemsSource = null;
            EditMenu.IsEnabled = !FtpAssetsTab.IsSelected;
        }

        private void EditMenuOpened(object sender, RoutedEventArgs e) {
            if(BoxartTab.IsSelected)
                ((MenuItem)EditMenu.Items[0]).IsEnabled = _boxart.HavePreview;
            else if(BackgroundTab.IsSelected)
                ((MenuItem)EditMenu.Items[0]).IsEnabled = _background.HavePreview;
            else if(IconBannerTab.IsSelected) {
                ((MenuItem)EditMenu.Items[0]).IsEnabled = _iconBanner.HaveIcon;
                ((MenuItem)EditMenu.Items[3]).IsEnabled = _iconBanner.HaveBanner;
            }
            else if(ScreenshotsTab.IsSelected) {
                ((MenuItem)EditMenu.Items[0]).IsEnabled = _screenshots.HavePreview;
                ((MenuItem)EditMenu.Items[3]).IsEnabled = _screenshots.HavePreview;
            }
        }

        private void SaveAllAssetsOnClick(object sender, RoutedEventArgs e) {
            var ipd = new InputDialog(this, "Por favor, especifique el TitleID:");
            if(ipd.ShowDialog() != true || string.IsNullOrWhiteSpace(ipd.Value))
                return;
            var fsd = new VistaFolderBrowserDialog {
                                                       Description = "Seleccione dónde guardar los archivos de recurso"
                                                   };
            if(fsd.ShowDialog(this) != true)
                return;
            var name = ipd.Value;
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 var filename = Path.Combine(fsd.SelectedPath, string.Format("GC{0}.asset", name));
                                 if(_boxart.HavePreview || !File.Exists(filename))
                                     _boxart.Save(filename);
                                 filename = Path.Combine(fsd.SelectedPath, string.Format("BK{0}.asset", name));
                                 if(_background.HavePreview || !File.Exists(filename))
                                     _background.Save(filename);
                                 filename = Path.Combine(fsd.SelectedPath, string.Format("GL{0}.asset", name));
                                 if(_iconBanner.HaveBanner || _iconBanner.HaveIcon || !File.Exists(filename))
                                     _iconBanner.Save(filename);
                                 filename = Path.Combine(fsd.SelectedPath, string.Format("SS{0}.asset", name));
                                 if(_screenshots.HaveScreenshots || !File.Exists(filename))
                                     _screenshots.Save(filename);
                             }
                             catch(Exception ex) {
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void SaveAllAssetsFtpOnClick(object sender, RoutedEventArgs e) {
            if(!App.FtpOperations.ConnectionEstablished) {
                MessageBox.Show("ERROR: No se pudo establecer la conexión FTP", "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var dialog = new TitleAndDbIdDialog(this);
            if(dialog.ShowDialog() != true)
                return;
            var tid = dialog.TitleId;
            var aid = dialog.AssetId;
            var bw = new BackgroundWorker();
            bw.DoWork += (o, args) => {
                             try {
                                 if(_boxart.HavePreview)
                                     App.FtpOperations.SendAssetData(string.Format("GC{0}.asset", tid), aid, _boxart.GetData());
                                 if(_background.HavePreview)
                                     App.FtpOperations.SendAssetData(string.Format("BK{0}.asset", tid), aid, _background.GetData());
                                 if(_iconBanner.HaveBanner || _iconBanner.HaveIcon)
                                     App.FtpOperations.SendAssetData(string.Format("GL{0}.asset", tid), aid, _iconBanner.GetData());
                                 if(_screenshots.HaveScreenshots)
                                     App.FtpOperations.SendAssetData(string.Format("SS{0}.asset", tid), aid, _screenshots.GetData());
                             }
                             catch(Exception ex) {
                                 MessageBox.Show("Hubo un error al procesar su solicitud; consulte error.log para obtener más información...");
                                 SaveError(ex);
                             }
                         };
            bw.RunWorkerCompleted += (o, args) => BusyIndicator.Visibility = Visibility.Collapsed;
            BusyIndicator.Visibility = Visibility.Visible;
            bw.RunWorkerAsync();
        }

        private void FileOpening(object sender, ContextMenuEventArgs e) { FtpUpload.IsEnabled = App.FtpOperations.HaveSettings; }
    }
}