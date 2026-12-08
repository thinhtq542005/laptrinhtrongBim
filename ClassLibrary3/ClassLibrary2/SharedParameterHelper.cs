using System;
using System.IO;
using System.Reflection;
using System.Text;
using Autodesk.Revit.DB;

namespace ClassLibrary2
{
    internal class SharedParameterHelper
    {
        private readonly Autodesk.Revit.ApplicationServices.Application _app;
        private readonly Document _doc;
        private readonly string[] _parameterNames =
        {
            "ElementID",
            "Position_X1",
            "Position_Y1",
            "Position_Z1",
            "Position_X2",
            "Position_Y2",
            "Position_Z2"
        };

        public SharedParameterHelper(Autodesk.Revit.ApplicationServices.Application app, Document doc)
        {
            _app = app;
            _doc = doc;
        }

        public string ResolveSharedParameterFilePath()
        {
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppContext.BaseDirectory;
            string localFile = Path.Combine(dllDir, "shareparametter.txt");

            if (!File.Exists(localFile) || new FileInfo(localFile).Length == 0)
            {
                string header =
                    "# This is a Revit shared parameter file.\r\n" +
                    "# Do not edit manually.\r\n" +
                    "*META\tVERSION\tMINVERSION\r\n" +
                    "META\t2\t1\r\n" +
                    "*GROUP\tID\tNAME\r\n" +
                    "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\r\n";
                File.WriteAllText(localFile, header, Encoding.UTF8);
            }

            return localFile;
        }

        public void EnsureWallSharedParameters(string sharedParamPath)
        {
            _app.SharedParametersFilename = sharedParamPath;
            DefinitionFile defFile = _app.OpenSharedParameterFile()
                ?? throw new InvalidOperationException($"Không thể mở Shared Parameter file: {sharedParamPath}");

            DefinitionGroup group = defFile.Groups.get_Item("WallParameters")
                ?? defFile.Groups.Create("WallParameters");

            Category wallCategory = _doc.Settings.Categories.get_Item(BuiltInCategory.OST_Walls)
                ?? throw new InvalidOperationException("Không tìm thấy category OST_Walls.");

            CategorySet catSet = _app.Create.NewCategorySet();
            catSet.Insert(wallCategory);
            InstanceBinding instanceBinding = _app.Create.NewInstanceBinding(catSet);

            foreach (string paramName in _parameterNames)
            {
                Definition definition = group.Definitions.get_Item(paramName);
                if (definition == null)
                {
                    ExternalDefinitionCreationOptions options = new ExternalDefinitionCreationOptions(paramName, SpecTypeId.String.Text)
                    {
                        Visible = true,
                        UserModifiable = true
                    };
                    definition = group.Definitions.Create(options);
                }

                if (!_doc.ParameterBindings.Contains(definition))
                {
                    _doc.ParameterBindings.Insert(definition, instanceBinding, GroupTypeId.Text);
                }
                else
                {
                    ElementBinding? existingBinding = _doc.ParameterBindings.get_Item(definition) as ElementBinding;
                    if (existingBinding != null && !existingBinding.Categories.Contains(wallCategory))
                    {
                        existingBinding.Categories.Insert(wallCategory);
                        _doc.ParameterBindings.ReInsert(definition, existingBinding, GroupTypeId.Text);
                    }
                }
            }
        }

        public void SetTextParameter(Element elem, string paramName, string value)
        {
            Parameter? param = elem.LookupParameter(paramName);
            if (param == null)
            {
                foreach (Parameter p in elem.Parameters)
                {
                    if (string.Equals(p.Definition?.Name, paramName, StringComparison.OrdinalIgnoreCase))
                    {
                        param = p;
                        break;
                    }
                }
            }

            if (param != null && !param.IsReadOnly)
            {
                param.Set(value);
            }
        }
    }
}
