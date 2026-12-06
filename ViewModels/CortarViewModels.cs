using ArcGIS.Desktop.Framework.Contracts;
using ArcGIS.Desktop.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using ArcGIS.Core.CIM;
using ArcGIS.Core.Geometry;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Layouts;
using ArcGIS.Desktop.Mapping;
using System.Windows;
using ArcGIS.Desktop.Framework.Controls;
using ArcGIS.Desktop.Catalog;
using System.Reflection;
using System.Windows.Threading;
using ArcGIS.Desktop.GeoProcessing;
using ArcGIS.Core.Data;
using ArcGIS.Desktop.Core.Geoprocessing;
using System.Security.Policy;
using ArcGIS.Core.Internal.CIM;
using ArcGIS.Desktop.Internal.Catalog;
using ArcGIS.Core.Data.DDL;
using ArcGIS.Core.Data.UtilityNetwork.Trace;
using ArcGIS.Desktop.Core;
using Microsoft.Win32;
using ArcGIS.Core.Data.Mapping;
using ActiproSoftware.Products.Ribbon;
using ArcGIS.Desktop.Editing;
using System.Dynamic;
using ArcGIS.Core.Data.Exceptions;
using System.Windows.Media.Animation;
using Newtonsoft.Json;
using System.IO;
using ArcGIS.Desktop.Internal.Core;



namespace cutapitud_2.ViewModels
{
    public class CortarViewModel : PropertyChangedBase
    {
        private string _selectedFolderPath;
        public ICommand generar_recorte { get;  }   
        public ICommand guardar_resultado { get; }
        public CortarViewModel()
        {
            guardar_resultado = new RelayCommand(async () =>
            {
                //Función que muestra un gestor de archivos para seleccionar la GDB de salida.
                try
                {

                    var saveFileDialog = new OpenItemDialog
                    {
                        Title = "Seleccione GDB de salida resultados",
                        InitialLocation = @"C:\Data",
                        Filter = ItemFilters.Geodatabases
                    };

                    bool? ok = saveFileDialog.ShowDialog();

                    if (ok.HasValue)
                    {
                        foreach(GDBProjectItem item in saveFileDialog.Items)
                        {
                            ruta_gdb_salida = item.Path;
                            //MessageBox.Show($"You entered: {FolderPath}", "Test", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Captura y maneja cualquier excepción que ocurra
                    MessageBox.Show($"Error al abrir el diálogo de selección de archivos: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    
                }
            });

            generar_recorte = new RelayCommand(async () =>
            {
                //string otherPolygonPath = @"C:\Path\To\Other\Polygon.shp"; // manual path to other polygon
                if (!FronteraAgricolaChecked && !Top10Checked && !SeguridadAlimentariaChecked)
                {
                    MessageBox.Show("Seleccione al menos un Grupo de Información Agropecuaria", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                else
                {
                        try
                        {
                            string polygonPath = SelectedPolygonUri; //ruta_poli_interes;
                            if (polygonPath == null)
                            {
                                MessageBox.Show("Por favor seleccione un poligono de interes en el desplegable", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                            }
                        if (string.IsNullOrEmpty(ruta_gdb_salida) || !ruta_gdb_salida.EndsWith(".gdb", StringComparison.OrdinalIgnoreCase))
                        {
                            MessageBox.Show("Por favor seleccione una GDB válida de salida de resultados", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var results = leer_json(FronteraAgricolaChecked, SeguridadAlimentariaChecked, Top10Checked);

                            foreach (var (gdb, capaInfo) in results)
                            {
                                string[] polygonPaths = polygonPath.Split(';');
                                //MessageBox.Show($"gdb es: {gdb} y la capa es: {capaInfo}", "Information", MessageBoxButton.OK, MessageBoxImage.Information);

                                #region Recorte de Frontera agricola
                                if (capaInfo.StartsWith("fa", StringComparison.OrdinalIgnoreCase) || capaInfo.Contains("frontera", StringComparison.OrdinalIgnoreCase))
                                {
                                    //MessageBox.Show($"gdb es: {gdb} y la capa es: {capaInfo}", "Information", MessageBoxButton.OK, MessageBoxImage.Information);

                                    await QueuedTask.Run(() =>
                                    {
                                        try
                                        {
                                            using (Geodatabase gdb_upra = new ArcGIS.Core.Data.Geodatabase(new FileGeodatabaseConnectionPath(new Uri(gdb))))
                                            {

                                                using (Geodatabase gdb_salida = new ArcGIS.Core.Data.Geodatabase(new FileGeodatabaseConnectionPath(new Uri(ruta_gdb_salida))))
                                                {
                                                    FeatureClassDefinition resultadoFeatureClassDefinition = gdb_upra.GetDefinition<FeatureClassDefinition>(capaInfo);



                                                    ArcGIS.Core.Geometry.SpatialReference spatialReference = resultadoFeatureClassDefinition.GetSpatialReference();

                                                    crear_feature_class(gdb_salida, resultadoFeatureClassDefinition, $"Resultado_{capaInfo}");
                                                    var map = MapView.Active.Map;
                                                    if (map == null)
                                                    {

                                                        MessageBox.Show("No se encontró ningun mapa", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                                                        return;
                                                    }

                                                    // Find the FeatureLayer that matches the selected URI
                                                    FeatureLayer targetLayer = null;
                                                    foreach (var layer in map.GetLayersAsFlattenedList())
                                                    {
                                                        if (layer is FeatureLayer featureLayer && featureLayer.URI == polygonPath)
                                                        {
                                                            targetLayer = featureLayer;
                                                            break;
                                                        }
                                                    }

                                                    if (targetLayer == null)
                                                    {
                                                        MessageBox.Show("No se encontró ningun mapa", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                                                        return;
                                                    }

                                                    // Access the FeatureClass from the found FeatureLayer
                                                    FeatureClass poli_interes = targetLayer.GetFeatureClass();

                                                    FeatureClass capa_upra = gdb_upra.OpenDataset<ArcGIS.Core.Data.FeatureClass>(capaInfo);

                                                    FeatureClass poli_resultado = gdb_salida.OpenDataset<ArcGIS.Core.Data.FeatureClass>($"Resultado_{capaInfo}");

                                                    procesar_recorte_frontera(poli_interes, capa_upra, spatialReference, poli_resultado, resultadoFeatureClassDefinition);
                                                    Project.Current.SaveEditsAsync();
                                                    Project.Current.SetIsEditingEnabledAsync(true);
                                                }
                                            }
                                        }

                                        catch (Exception ex)
                                        {
                                            // If the table is not found or any other error occurs, show a message
                                            MessageBox.Show($"La capa para Frontera Agrícola: {capaInfo} no se encontró. Se generarán resultados sin ella.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                                        }                                    
                                    });
                                }
                                #endregion
                                #region Recorte de zonas de aptitud
                                else
                                {
                                    //MessageBox.Show($"gdb es: {gdb} y la capa es: {capaInfo}", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                                    await QueuedTask.Run(() =>
                                    {
                                        try 
                                        {
                                            using (Geodatabase gdb_upra = new ArcGIS.Core.Data.Geodatabase(new FileGeodatabaseConnectionPath(new Uri(gdb))))
                                            {
                                                using (Geodatabase gdb_salida = new ArcGIS.Core.Data.Geodatabase(new FileGeodatabaseConnectionPath(new Uri(ruta_gdb_salida))))
                                                {

                                                    FeatureClassDefinition resultadoFeatureClassDefinition = gdb_upra.GetDefinition<FeatureClassDefinition>(capaInfo);
                                                    ArcGIS.Core.Geometry.SpatialReference spatialReference = resultadoFeatureClassDefinition.GetSpatialReference();
                                                    //Creación de FeatureClass en la GDB de salida
                                                    crear_individual_feature_class(gdb_salida, resultadoFeatureClassDefinition, $"Resultado_{capaInfo}");
                                                    var map = MapView.Active.Map;
                                                    if (map == null)
                                                    {
                                                        Console.WriteLine("No active map found.");
                                                        return;
                                                    }

                                                    // Find the FeatureLayer that matches the selected URI
                                                    FeatureLayer targetLayer = null;
                                                    foreach (var layer in map.GetLayersAsFlattenedList())
                                                    {
                                                        if (layer is FeatureLayer featureLayer && featureLayer.URI == polygonPath)
                                                        {
                                                            targetLayer = featureLayer;
                                                            break;
                                                        }
                                                    }

                                                    if (targetLayer == null)
                                                    {
                                                        Console.WriteLine("No matching FeatureLayer found for the selected URI.");
                                                        return;
                                                    }

                                                    // Access the FeatureClass from the found FeatureLayer
                                                    FeatureClass poli_interes = targetLayer.GetFeatureClass();

                                                    FeatureClass capa_upra = gdb_upra.OpenDataset<ArcGIS.Core.Data.FeatureClass>(capaInfo);

                                                    FeatureClass poli_resultado = gdb_salida.OpenDataset<ArcGIS.Core.Data.FeatureClass>($"Resultado_{capaInfo}");

                                                    procesar_recorte_aptitud(poli_interes, capa_upra, spatialReference, poli_resultado, resultadoFeatureClassDefinition, capaInfo);
                                                    Project.Current.SaveEditsAsync();
                                                    Project.Current.SetIsEditingEnabledAsync(true);

                                                }
                                            }
                                        }

                                        catch (Exception ex) 
                                        {
                                            // If the table is not found or any other error occurs, show a message
                                            MessageBox.Show($"La capa para zonificación de: {capaInfo} no se encontró. Se generarán resultados sin ella.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                                        }
                                                                                 
                                    });
                                }
                                #endregion

                            }
                        }
                        catch (Exception ex)
                        {
                            // Handle any exceptions that occur during geoprocessing
                            MessageBox.Show($"Error processing polygon: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    
                        
                }
            });
        }

        private void crear_feature_class(Geodatabase gdb_output, FeatureClassDefinition definition, string newFeatureClassName) 
        {
            FeatureClassDescription featureClassDescription = new FeatureClassDescription(definition);
       
            SchemaBuilder schemaBuilder = new SchemaBuilder(gdb_output);
            schemaBuilder.Create(featureClassDescription);
            schemaBuilder.Rename(featureClassDescription, newFeatureClassName);


            bool success = schemaBuilder.Build();
            if (!success)
            {
                IReadOnlyList<string> errorMessages = schemaBuilder.ErrorMessages;
                // Handle errors here, e.g., log the error messages
            }
        }

        private void crear_individual_feature_class(Geodatabase gdb_output, FeatureClassDefinition definition, string newFeatureClassName) //, string newFeatureClassName
        {


            ArcGIS.Core.Data.DDL.FieldDescription objectIDFielDescription = ArcGIS.Core.Data.DDL.FieldDescription.CreateObjectIDField();

            ArcGIS.Core.Data.DDL.FieldDescription gridcodeIDFielDescription = ArcGIS.Core.Data.DDL.FieldDescription.CreateIntegerField("gridcode");
            ArcGIS.Core.Data.DDL.FieldDescription areahaIDFielDescription = new ArcGIS.Core.Data.DDL.FieldDescription("area_ha",FieldType.Double);
            ArcGIS.Core.Data.DDL.FieldDescription cultivoFielDescription = ArcGIS.Core.Data.DDL.FieldDescription.CreateStringField("cultivo", 255);

            ArcGIS.Core.Data.DDL.FieldDescription aptitudFielDescription = ArcGIS.Core.Data.DDL.FieldDescription.CreateStringField("aptitud", 20);

            List<ArcGIS.Core.Data.DDL.FieldDescription> fieldDescriptions = new List<ArcGIS.Core.Data.DDL.FieldDescription>()
            { objectIDFielDescription,gridcodeIDFielDescription,cultivoFielDescription,aptitudFielDescription, areahaIDFielDescription};

            ShapeDescription shapeDescription = new ShapeDescription(definition);

            FeatureClassDescription featureClassDescription = new FeatureClassDescription(newFeatureClassName, fieldDescriptions,shapeDescription);
            SchemaBuilder schemaBuilder = new SchemaBuilder(gdb_output);
            schemaBuilder.Create(featureClassDescription);
            //schemaBuilder.Rename(featureClassDescription, newFeatureClassName);

            bool success = schemaBuilder.Build();
            if (!success)
            {
                IReadOnlyList<string> errorMessages = schemaBuilder.ErrorMessages;
                // Handle errors here, e.g., log the error messages
            }
        }

        private void procesar_recorte_aptitud(FeatureClass poli_interes, FeatureClass capa_upra, ArcGIS.Core.Geometry.SpatialReference spatialReference, FeatureClass poli_resultado, FeatureClassDefinition resultadoFeatureClassDefinition, string capaInfo)
        {
            ArcGIS.Core.Data.QueryFilter filter = new ArcGIS.Core.Data.QueryFilter();
            filter.WhereClause = "1=1"; // select all features

            string message = String.Empty;
            bool creationResult = false;

            // Search for features in the first FeatureClass
            using (RowCursor cursor1 = poli_interes.Search(filter, true))
            {
                while (cursor1.MoveNext())
                {
                    using (var row = cursor1.Current)
                    {
                        long oid1 = row.GetObjectID();
                        // get the shape from the row
                        Feature feature1 = row as Feature;
                        ArcGIS.Core.Geometry.Polygon poligono1 = feature1.GetShape() as ArcGIS.Core.Geometry.Polygon;
                        ArcGIS.Core.Geometry.Geometry poligono1_1 = GeometryEngine.Instance.Project(poligono1, spatialReference);
                        
                        using (RowCursor cursor2 = capa_upra.Search(filter, true))
                        {
                            while (cursor2.MoveNext())
                            {
                                using (var row2 = cursor2.Current)
                                {
                                    long oid2 = row2.GetObjectID();
                                    // get the shape from the row
                                    Feature feature2 = row2 as Feature;
                                    ArcGIS.Core.Geometry.Polygon poligono2 = feature2.GetShape() as ArcGIS.Core.Geometry.Polygon;
                                    
                                    if (resultadoFeatureClassDefinition.GetSpatialReference() == spatialReference)
                                    {
                                        bool instersects = GeometryEngine.Instance.Intersects(poligono1_1, poligono2);
                                        if (instersects == true)
                                        {
                                            ArcGIS.Core.Geometry.Polygon resultado = GeometryEngine.Instance.Intersection(poligono1_1, poligono2) as ArcGIS.Core.Geometry.Polygon;
                                            //MessageBox.Show($"la referencia espacial dela interseccion es: {resultado.Area}", "Test", MessageBoxButton.OK, MessageBoxImage.Information);
                                            EditOperation editOperation = new EditOperation();
                                            editOperation.Callback(context =>
                                            {
                                                FeatureClassDefinition capaupraDefinition = capa_upra.GetDefinition();
                                                //int municipioIndex = capaupraDefinition.FindField("municipio");
                                                //int departamenIndex = capaupraDefinition.FindField("departamen");
                                                //int cod_deparIndex = capaupraDefinition.FindField("cod_depart");
                                                int gridcodeIndex = capaupraDefinition.FindField("gridcode");

                                                int aptitudIndex = capaupraDefinition.FindField("aptitud");
                                                //int consecutivIndex = capaupraDefinition.FindField("consecutiv");
                                                using (ArcGIS.Core.Data.RowBuffer rowBuffer = poli_resultado.CreateRowBuffer())
                                                {
                                                    //rowBuffer[capaupraIndex] = "wMain";
                                                    //rowBuffer["OBJECTID"] = capaupraDefinition.GetObjectIDField();

                                                    //rowBuffer["municipio"] = row2.GetOriginalValue(municipioIndex);
                                                    //rowBuffer["departamen"] = row2.GetOriginalValue(departamenIndex);
                                                    //rowBuffer["cod_depart"] = row2.GetOriginalValue(cod_deparIndex);  
                                                    //rowBuffer["cod_dane_m"] = row2.GetOriginalValue(); 
                                                    rowBuffer["gridcode"] = row2.GetOriginalValue(gridcodeIndex);
                                                    rowBuffer["cultivo"] = capaInfo;
                                                    rowBuffer["aptitud"] = row2.GetOriginalValue(aptitudIndex); 
                                                    rowBuffer["area_ha"] = (resultado.Area)/10000;
                                                    //rowBuffer["consecutiv"] = row2.GetOriginalValue(consecutivIndex); 
                                                    //rowBuffer["fk_mpio"] = row2.GetOriginalValue(11); 
                                                    //rowBuffer["fk_zona_co"] = row2.GetOriginalValue(12); 
                                                    rowBuffer[resultadoFeatureClassDefinition.GetShapeField()] = resultado; //new PolygonBuilderEx(newCoordinates).ToGeometry()
                                                    using (Feature fila = poli_resultado.CreateRow(rowBuffer))
                                                    
                                                    {
                                                        fila.Store();
                                                        context.Invalidate(fila);
                                                    }
                                                }
                                            }, poli_resultado);
                                            try
                                            {
                                                creationResult = editOperation.Execute();
                                               if (!creationResult) message = editOperation.ErrorMessage;
                                               
                                            }
                                            catch (GeodatabaseException exObj)
                                            {
                                                message = exObj.Message;
                                            }
                                        }

                                    }
                                    else
                                    {
                                        continue;
                                    }

                                }
                            }
                        }
                    }
                }
            }
        }

        private void procesar_recorte_frontera(FeatureClass poli_interes, FeatureClass capa_upra, ArcGIS.Core.Geometry.SpatialReference spatialReference, FeatureClass poli_resultado, FeatureClassDefinition resultadoFeatureClassDefinition)
        {
            ArcGIS.Core.Data.QueryFilter filter = new ArcGIS.Core.Data.QueryFilter();
            filter.WhereClause = "1=1"; // select all features

            string message = String.Empty;
            bool creationResult = false;

            // Search for features in the first FeatureClass
            using (RowCursor cursor1 = poli_interes.Search(filter, true))
            {
                while (cursor1.MoveNext())
                {
                    using (var row = cursor1.Current)
                    {
                        long oid1 = row.GetObjectID();
                        // get the shape from the row
                        Feature feature1 = row as Feature;
                        ArcGIS.Core.Geometry.Polygon poligono1 = feature1.GetShape() as ArcGIS.Core.Geometry.Polygon;
                        ArcGIS.Core.Geometry.Geometry poligono1_1 = GeometryEngine.Instance.Project(poligono1, spatialReference);

                        using (RowCursor cursor2 = capa_upra.Search(filter, true))
                        {
                            while (cursor2.MoveNext())
                            {
                                using (var row2 = cursor2.Current)
                                {
                                    long oid2 = row2.GetObjectID();
                                    // get the shape from the row
                                    Feature feature2 = row2 as Feature;
                                    ArcGIS.Core.Geometry.Polygon poligono2 = feature2.GetShape() as ArcGIS.Core.Geometry.Polygon;

                                    if (resultadoFeatureClassDefinition.GetSpatialReference() == spatialReference)
                                    {
                                        bool instersects = GeometryEngine.Instance.Intersects(poligono1_1, poligono2);
                                        if (instersects == true)
                                        {
                                            ArcGIS.Core.Geometry.Polygon resultado = GeometryEngine.Instance.Intersection(poligono1_1, poligono2) as ArcGIS.Core.Geometry.Polygon;
                                            //MessageBox.Show($"la referencia espacial dela interseccion es: {resultado.Area}", "Test", MessageBoxButton.OK, MessageBoxImage.Information);
                                            EditOperation editOperation = new EditOperation();
                                            editOperation.Callback(context =>
                                            {
                                                FeatureClassDefinition capaupraDefinition = capa_upra.GetDefinition();
                                                FeatureClassDefinition resultadoDefinition = poli_resultado.GetDefinition();
                                                using (ArcGIS.Core.Data.RowBuffer rowBuffer = poli_resultado.CreateRowBuffer())
                                                {
                                                    // Copia todos los atributos de la capa de Frontera Agrícola que existen en la capa de resultado,
                                                    // para aceptar las distintas versiones de la capa de la UPRA (fa_2024, Frontera_Agricola_Jun2025, ...)
                                                    foreach (ArcGIS.Core.Data.Field campo in capaupraDefinition.GetFields())
                                                    {
                                                        if (!campo.IsEditable || campo.FieldType == FieldType.OID || campo.FieldType == FieldType.Geometry || campo.FieldType == FieldType.GlobalID)
                                                            continue;
                                                        if (resultadoDefinition.FindField(campo.Name) < 0)
                                                            continue;
                                                        rowBuffer[campo.Name] = row2.GetOriginalValue(capaupraDefinition.FindField(campo.Name));
                                                    }
                                                    // Área del recorte en hectáreas
                                                    if (resultadoDefinition.FindField("area_ha") >= 0)
                                                        rowBuffer["area_ha"] = (resultado.Area) / 10000;

                                                    rowBuffer[resultadoFeatureClassDefinition.GetShapeField()] = resultado; //new PolygonBuilderEx(newCoordinates).ToGeometry()
                                                    using (Feature fila = poli_resultado.CreateRow(rowBuffer))

                                                    {
                                                        fila.Store();
                                                        context.Invalidate(fila);
                                                    }
                                                }
                                            }, poli_resultado);
                                            try
                                            {
                                                creationResult = editOperation.Execute();
                                                if (!creationResult) message = editOperation.ErrorMessage;

                                            }
                                            catch (GeodatabaseException exObj)
                                            {
                                                message = exObj.Message;
                                            }
                                        }

                                    }
                                    else
                                    {
                                        continue;
                                    }

                                }
                            }
                        }
                    }
                }
            }
        }

        private List<(string gdb, string capaInfo)> leer_json(bool FronteraAgricolaChecked, bool SeguridadAlimentariaChecked, bool Top10Checked)
        {
            string jsonPath = @"C:\CutAptitud_2\ArchivoPrueba.json";
            // Leer el archivo JSON
            string jsonContent = File.ReadAllText(jsonPath);
            // Deserializar el JSON en un objeto Rootobject
            Rootobject rootObject = JsonConvert.DeserializeObject<Rootobject>(jsonContent);
            List<(string gdb, string capaInfo)> results = new List<(string gdb, string capaInfo)>();
            int option = 0;
            if (Top10Checked is true && FronteraAgricolaChecked is false && SeguridadAlimentariaChecked is false)
            {
                option = 1;
            }
            else if (Top10Checked is false && FronteraAgricolaChecked is true && SeguridadAlimentariaChecked is false)
            {
                option = 2;
            }
            else if (Top10Checked is false && FronteraAgricolaChecked is false && SeguridadAlimentariaChecked is true)
            {
                option = 3;
            }
            else if (Top10Checked is true && FronteraAgricolaChecked is false && SeguridadAlimentariaChecked is true)
            {
                option = 4;
            }
            else if (Top10Checked is true && FronteraAgricolaChecked is true && SeguridadAlimentariaChecked is false)
            {
                option = 5;
            }
            else if (Top10Checked is false && FronteraAgricolaChecked is true && SeguridadAlimentariaChecked is true)
            {
                option = 6;
            }
            else if (Top10Checked is true && FronteraAgricolaChecked is true && SeguridadAlimentariaChecked is true)
            {
                option = 7;
            }

            switch (option)
            {
                
                case 1:
                    #region "Imprimir URLs de Zonificaciones"
                    Zonificaciones zonificaciones = rootObject.Zonificaciones;
                    Console.WriteLine("URLs de Zonificaciones:");
                    foreach (var property in typeof(Zonificaciones).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(zonificaciones);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }

                    }
                    #endregion
                    break;
                case 2:
                    #region "Imprimir URLs Frontera"
                    // Acceder a la propiedad "FronteraAgricola" de "Rootobject"
                    FronteraAgricola urlFA = rootObject.FronteraAgricola;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Frontera Agrícola:");
                    foreach (var property in typeof(FronteraAgricola).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlFA);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }

                    }
                    #endregion
                    break;
                case 3:
                    #region "Imprimir URLs Seguridad alimentaria"
                    // Acceder a la propiedad "FronteraAgricola" de "Rootobject"
                    SeguidadAlimentaria urlSA = rootObject.SeguidadAlimentaria;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Seguridad Alimentaria:");
                    foreach (var property in typeof(SeguidadAlimentaria).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlSA);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    #endregion
                    break;
                case 4:
                    #region "Imprimir URLs Seguridad alimentaria"
                    SeguidadAlimentaria urlSA_4 = rootObject.SeguidadAlimentaria;
                    Zonificaciones zo_4 = rootObject.Zonificaciones;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Seguridad Alimentaria:");
                    foreach (var property in typeof(SeguidadAlimentaria).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlSA_4);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    foreach (var property in typeof(Zonificaciones).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(zo_4);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                        #endregion
                        break;
                case 5:
                    #region "Imprimir URLs Seguridad alimentaria"
                    Zonificaciones urlZO_5 = rootObject.Zonificaciones;
                    FronteraAgricola urlFA_5 = rootObject.FronteraAgricola;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Seguridad Alimentaria:");
                    foreach (var property in typeof(Zonificaciones).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlZO_5);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    foreach (var property in typeof(FronteraAgricola).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlFA_5);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));
                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    #endregion
                    break;
                case 6:
                    #region "Imprimir URLs Seguridad alimentaria"
                    SeguidadAlimentaria urlSA_6 = rootObject.SeguidadAlimentaria;
                    FronteraAgricola urlFA_6 = rootObject.FronteraAgricola;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Seguridad Alimentaria:");
                    foreach (var property in typeof(SeguidadAlimentaria).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlSA_6);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    foreach (var property in typeof(FronteraAgricola).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlFA_6);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));
                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    #endregion
                    break;
                case 7:
                    #region "Imprimir URLs Seguridad alimentaria"
                    Zonificaciones urlZO_7 = rootObject.Zonificaciones;
                    SeguidadAlimentaria urlSA_7 = rootObject.SeguidadAlimentaria;
                    FronteraAgricola urlFA_7 = rootObject.FronteraAgricola;
                    // Imprimir todas las URLs de Frontera Agrícola
                    Console.WriteLine("URLs de Seguridad Alimentaria:");
                    foreach (var property in typeof(Zonificaciones).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlZO_7);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    foreach (var property in typeof(SeguidadAlimentaria).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlSA_7);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));

                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    foreach (var property in typeof(FronteraAgricola).GetProperties())
                    {
                        string fullPath = (string)property.GetValue(urlFA_7);
                        Console.WriteLine($"{property.Name}: {fullPath}");

                        // Find the last backslash
                        int lastBackslashIndex = fullPath.LastIndexOf('\\');
                        // Check if the backslash was found
                        if (lastBackslashIndex != -1)
                        {
                            // Extract the .gdb path
                            string gdb = fullPath.Substring(0, lastBackslashIndex);
                            // Extract the layer name
                            string capaInfo = fullPath.Substring(lastBackslashIndex + 1);

                            // Output the results
                            Console.WriteLine($"gdb = '{gdb}'");
                            Console.WriteLine($"capaInfo = '{capaInfo}'");
                            results.Add((gdb, capaInfo));
                        }
                        else
                        {
                            Console.WriteLine("Invalid path format.");
                        }
                    }
                    #endregion
                    break;

                default:
                    Console.WriteLine("Opción inválida");
                    break;
            }
            // Return default values if no valid path was found
            return results;

        }
    
        public string SelectedFolderPath
        {
            get { return _selectedFolderPath; }
            private set { _selectedFolderPath = value; 
                NotifyPropertyChanged(nameof(SelectedFolderPath)); }
        }

        private string _folderPath;
        public string ruta_gdb_salida
        {
            get { return _folderPath; }
            set { SetProperty(ref _folderPath, value); }
        }

        
        private string _polygonPath;

        public string ruta_poli_interes
        {
            get { return _polygonPath; }
            set { SetProperty(ref _polygonPath, value); }
        }
        private string _selectedPolygonUri;
        public string SelectedPolygonUri
        {
            get { return _selectedPolygonUri; }
            set
            {
                _selectedPolygonUri = value;
                NotifyPropertyChanged(nameof(SelectedPolygonUri));
            }
        }



        private bool _fronteraAgricolaChecked;
        public bool FronteraAgricolaChecked
        {
            get { return _fronteraAgricolaChecked; }
            set { SetProperty(ref _fronteraAgricolaChecked, value); }
        }

        private bool _top10Checked;
        public bool Top10Checked
        {
            get { return _top10Checked; }
            set { SetProperty(ref _top10Checked, value); }
        }

        private bool _seguridadAlimentariaChecked;
        public bool SeguridadAlimentariaChecked
        {
            get { return _seguridadAlimentariaChecked; }
            set { SetProperty(ref _seguridadAlimentariaChecked, value); }
        }

    }
}
