//
// 	OnlineAssetsControl.xaml.cs
// 	AuroraAssetEditor
//
// 	Created by Swizzy on 10/05/2015
// 	Copyright (c) 2015 Swizzy. All rights reserved.
// 	Traducción al español por JRS11InGame

namespace AuroraAssetEditor.Controls {
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Drawing.Imaging;
    using System.Globalization;
    using System.IO;
    using System.Text.RegularExpressions;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Input;
    using System.Windows.Media.Imaging;
    using Classes;
    using Image = System.Drawing.Image;

    /// <summary>
    ///     Lógica de interacción para OnlineAssetsControl.xaml
    /// </summary>
    public partial class OnlineAssetsControl {
        private readonly BackgroundControl _background;
        private readonly UIElement[] _backgroundMenu;
        private readonly UIElement[] _bannerMenu;
        private readonly BoxartControl _boxart;
        private readonly UIElement[] _coverMenu;
        private readonly IconBannerControl _iconBanner;
        private readonly UIElement[] _iconMenu;
        private readonly MainWindow _main;
        private readonly ScreenshotsControl _screenshots;
        private readonly UIElement[] _screenshotsMenu;
        private readonly BackgroundWorker _unityWorker = new BackgroundWorker();
        private readonly XboxAssetDownloader _xboxAssetDownloader = new XboxAssetDownloader();
        private readonly BackgroundWorker _xboxWorker = new BackgroundWorker();
        private Image _img;
        private string _keywords;
        private XboxLocale[] _locales;
        private uint _titleId;
        private XboxUnity.XboxUnityAsset[] _unityResult;
        private XboxTitleInfo[] _xboxResult;

        public OnlineAssetsControl(MainWindow main, BoxartControl boxart, BackgroundControl background, IconBannerControl iconBanner, ScreenshotsControl screenshots) {
            InitializeComponent();
            XboxAssetDownloader.StatusChanged += StatusChanged;
            _main = main;
            _boxart = boxart;
            _background = background;
            _iconBanner = iconBanner;
            _screenshots = screenshots;
            SourceBox.SelectedIndex = 0;

            #region Trabajador de locales de Xbox.com

            var bw = new BackgroundWorker();
            bw.DoWork += LocaleWorkerDoWork;
            bw.RunWorkerCompleted += (sender, args) => {
                                         LocaleBox.ItemsSource = _locales;
                                         SourceBox.Items.Add("Xbox.com");
                                         var index = 0;
                                         for(var i = 0; i < _locales.Length; i++) {
                                             if(!_locales[i].Locale.Equals("en-us", StringComparison.CurrentCultureIgnoreCase))
                                                 continue;
                                             index = i;
                                             break;
                                         }
                                         LocaleBox.SelectedIndex = index;
                                     };
            bw.RunWorkerAsync();

            #endregion

            #region Trabajador de Unity

            _unityWorker.DoWork += (o, args) => {
                                       try {
                                           _unityResult = XboxUnity.GetUnityCoverInfo(args.Argument.ToString());
                                           Dispatcher.Invoke(new Action(() => StatusMessage.Text = "Descarga de información del recurso finalizada..."));
                                           args.Result = true;
                                       }
                                       catch(Exception ex) {
                                           MainWindow.SaveError(ex);
                                           Dispatcher.Invoke(new Action(() => StatusMessage.Text = "Se ha producido un error; consulte error.log para obtener más información..."));
                                           args.Result = false;
                                       }
                                   };
            _unityWorker.RunWorkerCompleted += (o, args) => {
                                                   if((bool)args.Result) {
                                                       ResultBox.ItemsSource = _unityResult;
                                                       SearchResultCount.Text = _unityResult.Length.ToString(CultureInfo.InvariantCulture);
                                                   }
                                                   else {
                                                       ResultBox.ItemsSource = null;
                                                       SearchResultCount.Text = "0";
                                                   }
                                               };

            #endregion

            #region Trabajador de Xbox.com

            _xboxWorker.DoWork += (sender, args) => {
                                      try {
                                          _xboxResult = _keywords == null
                                                            ? _xboxAssetDownloader.GetTitleInfo(_titleId, args.Argument as XboxLocale)
                                                            : _xboxAssetDownloader.GetTitleInfo(_keywords, args.Argument as XboxLocale);
                                          Dispatcher.Invoke(new Action(() => StatusMessage.Text = "Descarga de información del recurso finalizada..."));
                                          args.Result = true;
                                      }
                                      catch(Exception ex) {
                                          MainWindow.SaveError(ex);
                                          Dispatcher.Invoke(new Action(() => StatusMessage.Text = "Se ha producido un error; consulte error.log para obtener más información..."));
                                          args.Result = false;
                                      }
                                  };
            _xboxWorker.RunWorkerCompleted += (sender, args) => {
                                                  if((bool)args.Result) {
                                                      var disp = new List<XboxTitleInfo.XboxAssetInfo>();
                                                      foreach(var info in _xboxResult)
                                                          disp.AddRange(info.AssetsInfo);
                                                      ResultBox.ItemsSource = disp;
                                                      SearchResultCount.Text = disp.Count.ToString(CultureInfo.InvariantCulture);
                                                  }
                                                  else {
                                                      ResultBox.ItemsSource = null;
                                                      SearchResultCount.Text = "0";
                                                  }
                                              };

            #endregion

            #region Menú de portada

            _coverMenu = new UIElement[] {
                                             new MenuItem {
                                                              Header = "Guardar portada en archivo"
                                                          },
                                             new MenuItem {
                                                              Header = "Establecer como portada"
                                                          }
                                         };
            ((MenuItem)_coverMenu[0]).Click += (sender, args) => MainWindow.SaveToFile(_img, "Seleccione dónde guardar la portada", "cover.png");
            ((MenuItem)_coverMenu[1]).Click += (sender, args) => _boxart.Load(_img);

            #endregion

            #region Menú de icono

            _iconMenu = new UIElement[] {
                                            new MenuItem {
                                                             Header = "Guardar icono en archivo"
                                                         },
                                            new MenuItem {
                                                             Header = "Establecer como icono"
                                                         }
                                        };
            ((MenuItem)_iconMenu[0]).Click += (sender, args) => MainWindow.SaveToFile(_img, "Seleccione dónde guardar el icono", "icon.png");
            ((MenuItem)_iconMenu[1]).Click += (sender, args) => _iconBanner.Load(_img, true);

            #endregion

            #region Menú de banner

            _bannerMenu = new UIElement[] {
                                              new MenuItem {
                                                               Header = "Guardar banner en archivo"
                                                           },
                                              new MenuItem {
                                                               Header = "Establecer como banner"
                                                           }
                                          };
            ((MenuItem)_bannerMenu[0]).Click += (sender, args) => MainWindow.SaveToFile(_img, "Seleccione dónde guardar el banner", "banner.png");
            ((MenuItem)_bannerMenu[1]).Click += (sender, args) => _iconBanner.Load(_img, false);

            #endregion

            #region Menú de fondo

            _backgroundMenu = new UIElement[] {
                                                  new MenuItem {
                                                                   Header = "Guardar fondo en archivo"
                                                               },
                                                  new MenuItem {
                                                                   Header = "Establecer como fondo"
                                                               }
                                              };
            ((MenuItem)_backgroundMenu[0]).Click += (sender, args) => MainWindow.SaveToFile(_img, "Seleccione dónde guardar el fondo", "background.png");
            ((MenuItem)_backgroundMenu[1]).Click += (sender, args) => _background.Load(_img);

            #endregion

            #region Menú de capturas de pantalla

            _screenshotsMenu = new UIElement[] {
                                                   new MenuItem {
                                                                    Header = "Guardar captura de pantalla en archivo"
                                                                },
                                                   new MenuItem {
                                                                    Header = "Reemplazar captura de pantalla actual"
                                                                },
                                                   new MenuItem {
                                                                    Header = "Añadir nueva captura de pantalla"
                                                                }
                                               };
            ((MenuItem)_screenshotsMenu[0]).Click += (sender, args) => MainWindow.SaveToFile(_img, "Seleccione dónde guardar la captura de pantalla", "screenshot.png");
            ((MenuItem)_screenshotsMenu[1]).Click += (sender, args) => _screenshots.Load(_img, true);
            ((MenuItem)_screenshotsMenu[2]).Click += (sender, args) => _screenshots.Load(_img, false);

            #endregion
        }

        private void LocaleWorkerDoWork(object sender, DoWorkEventArgs doWorkEventArgs) { _locales = XboxAssetDownloader.GetLocales(); }

        private void StatusChanged(object sender, StatusArgs e) { Dispatcher.Invoke(new Action(() => StatusMessage.Text = e.StatusMessage)); }

        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e) { e.Handled = !uint.TryParse(e.Text, NumberStyles.HexNumber, CultureInfo.CurrentCulture, out _titleId); }

        private void SourceBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            LocaleGrid.Visibility = SourceBox.SelectedIndex == 1 ? Visibility.Visible : Visibility.Hidden;
            //KeywordsButton.IsEnabled = SourceBox.SelectedIndex != 1;
        }

        private void ByTitleIdClick(object sender, RoutedEventArgs e) {
            uint.TryParse(TitleIdBox.Text, NumberStyles.HexNumber, CultureInfo.CurrentCulture, out _titleId);
            if(_unityWorker.IsBusy || _xboxWorker.IsBusy) {
                MessageBox.Show("Por favor, espere a que se complete la operación anterior.");
                return;
            }
            PreviewImg.Source = null;
            PreviewImg.ContextMenu.ItemsSource = null;
            _main.EditMenu.ItemsSource = null;
            _keywords = null;
            if(SourceBox.SelectedIndex == 0) {
                StatusMessage.Text = "Descargando información del recurso...";
                _unityWorker.RunWorkerAsync(_titleId.ToString("X08"));
            }
            else
                _xboxWorker.RunWorkerAsync(LocaleBox.SelectedItem);
        }

        private void ByKeywordsClick(object sender, RoutedEventArgs e) {
            if(_unityWorker.IsBusy || _xboxWorker.IsBusy) {
                MessageBox.Show("Por favor, espere a que se complete la operación anterior.");
                return;
            }
            PreviewImg.Source = null;
            PreviewImg.ContextMenu.ItemsSource = null;
            _main.EditMenu.ItemsSource = null;
            StatusMessage.Text = "Descargando información del recurso...";
            if(SourceBox.SelectedIndex == 0)
                _unityWorker.RunWorkerAsync(KeywordsBox.Text);
            else {
                _keywords = KeywordsBox.Text;
                _xboxWorker.RunWorkerAsync(LocaleBox.SelectedItem);
            }
        }

        private void SetPreview(Image img, int maxWidth, int maxHeight) {
            PreviewImg.MaxHeight = maxHeight;
            PreviewBox.MaxHeight = maxHeight + 20;
            PreviewImg.MaxWidth = maxWidth;
            PreviewBox.MaxWidth = maxWidth + 20;
            _img = img;
            var bi = new BitmapImage();
            bi.BeginInit();
            var ms = new MemoryStream();
            img.Save(ms, ImageFormat.Bmp);
            ms.Seek(0, SeekOrigin.Begin);
            bi.StreamSource = ms;
            bi.EndInit();
            PreviewImg.Source = bi;
        }

        private void ResultBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            var unity = ResultBox.SelectedItem as XboxUnity.XboxUnityAsset;
            if(unity != null) {
                if(!unity.HaveAsset) {
                    PreviewImg.Source = null;
                    PreviewImg.ContextMenu.ItemsSource = null;
                    _main.EditMenu.ItemsSource = null;
                    StatusMessage.Text = "Descargando datos del recurso...";
                    var bw = new BackgroundWorker();
                    bw.DoWork += (o, args) => {
                                     var asset = args.Argument as XboxUnity.XboxUnityAsset;
                                     if(asset != null)
                                         asset.GetCover();
                                 };
                    bw.RunWorkerCompleted += (o, args) => {
                                                 StatusMessage.Text = "Descarga de datos del recurso finalizada...";
                                                 ResultBox_SelectionChanged(null, null);
                                             };
                    bw.RunWorkerAsync(unity);
                }
                else {
                    SetPreview(unity.GetCover(), 900, 600);
                    PreviewImg.ContextMenu.ItemsSource = _coverMenu;
                    _main.EditMenu.ItemsSource = _coverMenu;
                }
            }
            else {
                var xbox = ResultBox.SelectedItem as XboxTitleInfo.XboxAssetInfo;
                if(xbox == null) {
                    PreviewImg.Source = null;
                    PreviewImg.ContextMenu.ItemsSource = null;
                    _main.EditMenu.ItemsSource = null;
                    return; // Desconocido
                }
                if(!xbox.HaveAsset) {
                    PreviewImg.Source = null;
                    StatusMessage.Text = "Descargando datos del recurso...";
                    var bw = new BackgroundWorker();
                    bw.DoWork += (o, args) => {
                                     var asset = args.Argument as XboxTitleInfo.XboxAssetInfo;
                                     if(asset != null)
                                         asset.GetAsset();
                                 };
                    bw.RunWorkerCompleted += (o, args) => {
                                                 StatusMessage.Text = "Descarga de datos del recurso finalizada...";
                                                 ResultBox_SelectionChanged(null, null);
                                             };
                    bw.RunWorkerAsync(xbox);
                    return;
                }
                switch(xbox.AssetType) {
                    case XboxTitleInfo.XboxAssetType.Icon:
                        SetPreview(xbox.GetAsset().Image, 64, 64);
                        PreviewImg.ContextMenu.ItemsSource = _iconMenu;
                        _main.EditMenu.ItemsSource = _iconMenu;
                        break;
                    case XboxTitleInfo.XboxAssetType.Banner:
                        SetPreview(xbox.GetAsset().Image, 420, 96);
                        PreviewImg.ContextMenu.ItemsSource = _bannerMenu;
                        _main.EditMenu.ItemsSource = _bannerMenu;
                        break;
                    case XboxTitleInfo.XboxAssetType.Background:
                        SetPreview(xbox.GetAsset().Image, 1280, 720);
                        PreviewImg.ContextMenu.ItemsSource = _backgroundMenu;
                        _main.EditMenu.ItemsSource = _backgroundMenu;
                        break;
                    case XboxTitleInfo.XboxAssetType.Screenshot:
                        SetPreview(xbox.GetAsset().Image, 1000, 562);
                        PreviewImg.ContextMenu.ItemsSource = _screenshotsMenu;
                        _main.EditMenu.ItemsSource = _screenshotsMenu;
                        break;
                }
            }
        }

        private void TitleIdBox_TextChanged(object sender, TextChangedEventArgs e) { TitleIdBox.Text = Regex.Replace(TitleIdBox.Text, "[^a-fA-F0-9]+", ""); }

        private void OnDragEnter(object sender, DragEventArgs e) { _main.OnDragEnter(sender, e); }

        private void OnDrop(object sender, DragEventArgs e) { _main.DragDrop(this, e); }
    }
}