using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace ClassLibrary3
{
    // 1. Bổ sung khai báo Class và kế thừa IExternalCommand
    [Transaction(TransactionMode.Manual)]
    public class GetFramingParameters : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            FilteredElementCollector collector = new FilteredElementCollector(doc);
            ElementCategoryFilter filter = new ElementCategoryFilter(BuiltInCategory.OST_StructuralFraming);

            IList<Element> wallList = collector.WherePasses(filter).WhereElementIsNotElementType().ToElements();

            StringBuilder sb = new StringBuilder();
            foreach (Element wall in wallList) //for each wall
            {
                sb.AppendLine(wall.Name + "::" + wall.Id);
                foreach (Parameter para in wall.Parameters) //for each parameter
                {
                    sb.Append(this.getParameterInfomation(para, doc, ":")); //print parameter information
                    sb.AppendLine();
                }
                sb.AppendLine();
            }
            MessageBox.Show(sb.ToString());
            return Result.Succeeded;
        }
        private string getParameterInfomation(Parameter para, Document doc, string seperator)
        {
            string defName = para.Definition.Name;
            switch (para.StorageType)
            {
                case StorageType.Double: //if the parameter is a double, use AsValueString() to return the value
                    return defName + seperator + para.AsValueString();
                case StorageType.ElementId:
                    ElementId id = para.AsElementId();
                    if (id != ElementId.InvalidElementId)
                    {
                        Element? elem = doc.GetElement(id);
                        return defName + seperator + (elem != null ? elem.Name : id.Value.ToString());
                    }
                    return defName + seperator + id.Value.ToString();
                case StorageType.String: //if it is a string, we can return it by AsString()
                    return defName + seperator + para.AsString();
                default:
                    return "unknown parameter";
            }
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class GetWallWidthParameters : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            FilteredElementCollector collector = new FilteredElementCollector(doc);
            ElementCategoryFilter filter = new ElementCategoryFilter(BuiltInCategory.OST_Walls);

            IList<Element> wallList = collector.WherePasses(filter).WhereElementIsNotElementType().ToElements();
            StringBuilder output = new StringBuilder("Tất cả các Walls trong BIM model :" + wallList.Count + "\r\n");

            foreach (Element e1 in wallList)
            {
                string elemName = e1.Id.ToString() + "\n";
                ElementType? type = doc.GetElement(e1.GetTypeId()) as ElementType;
                Parameter? h1 = type?.LookupParameter("Width");
                if (h1 != null)
                {
                    double hh1 = ChangeUnitFeetToMillimeter(h1.AsDouble());
                    elemName = elemName + "Width = " + hh1.ToString() + "\n";
                }
                output.Append(elemName);
                output.AppendLine();
            }
            MessageBox.Show(output.ToString());
            return Result.Succeeded;
        }

        private static double ChangeUnitFeetToMillimeter(double value)
        {
            return Math.Round(UnitUtils.ConvertFromInternalUnits(value, UnitTypeId.Millimeters), 2);
        }
    }
}
