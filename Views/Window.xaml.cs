using ArcGIS.Desktop.Mapping;
using cutapitud_2.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ArcGIS.Desktop.Catalog;
using Microsoft.Win32;
using System.Reflection;
using ArcGIS.Desktop.Core;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Core.CIM;

namespace cutapitud_2.Views
{
    /// <summary>
    /// Interaction logic for Window.xaml
    /// </summary>
    public partial class Window : ArcGIS.Desktop.Framework.Controls.ProWindow
    {
        // Reference to the ComboBox in XAML
        private System.Windows.Controls.ComboBox _myComboBox;

        public Window()
        {
            InitializeComponent();
            DataContext = new CortarViewModel();
            // Assuming you have named your ComboBox in XAML as "myComboBox"
            _myComboBox = FindName("myComboBox") as System.Windows.Controls.ComboBox;

            reconocer_contenido();

        }

        private async void reconocer_contenido()
        {
            // Get the current map
            var map = MapView.Active.Map;

            if (map == null)
            {
                Console.WriteLine("No active map found.");
                return;
            }

            // Clear existing items in the ComboBox
            _myComboBox.Items.Clear();

            foreach (var layer in map.GetLayersAsFlattenedList())
            {
                // Check if the layer is a FeatureLayer
                if (layer is FeatureLayer featureLayer && featureLayer.ShapeType == esriGeometryType.esriGeometryPolygon)
                {
                    // Access the name of the FeatureLayer
                    string layerName = layer.Name;

                    // Add items to the ComboBox
                    _myComboBox.Items.Add(layerName);
                }
            }

            // Set the SelectionChanged event handler outside the loop
            _myComboBox.SelectionChanged += (s, e) =>
            {
                if (_myComboBox.SelectedItem != null)
                {
                    // Get the selected item
                    string selectedItem = _myComboBox.SelectedItem.ToString();
                    Console.WriteLine($"Selected item: {selectedItem}"); // Debug message

                    // Find the corresponding feature class path
                    string featureClassPath = null;
                    foreach (var layer in map.GetLayersAsFlattenedList())
                    {
                        if (layer is FeatureLayer featureLayer && featureLayer.ShapeType == esriGeometryType.esriGeometryPolygon)
                        {
                            if (layer.Name == selectedItem)
                            {
                                featureClassPath = layer.URI;
                                break;
                            }
                        }
                    }

                    // Update the SelectedPolygonUri property
                    var viewModel = (CortarViewModel)DataContext; // Adjust as necessary
                    viewModel.SelectedPolygonUri = featureClassPath;
                }
                else
                {
                    Console.WriteLine("No item selected."); // Debug message
                }
            };
        }

        private void Top_10_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void guardar_resultado_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}

        

    

