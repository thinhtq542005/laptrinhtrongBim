using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;

namespace ClassLibrary2
{
    [Transaction(TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            // 1. Lấy các tường đang chọn (hoặc yêu cầu người dùng chọn tường)
            WallSelectionHelper selectionHelper = new WallSelectionHelper(uidoc, doc);
            List<Wall> walls = selectionHelper.GetSelectedWalls();
            if (walls.Count == 0)
            {
                return Result.Cancelled;
            }

            SharedParameterHelper paramHelper = new SharedParameterHelper(commandData.Application.Application, doc);
            string sharedParamPath = paramHelper.ResolveSharedParameterFilePath();
            string previousSharedParamFile = commandData.Application.Application.SharedParametersFilename;

            try
            {
                using (Transaction trans = new Transaction(doc, "Add Wall Coordinates Shared Parameters"))
                {
                    trans.Start();

                    // 2. Tạo và gắn 7 Shared Parameters vào category Walls
                    paramHelper.EnsureWallSharedParameters(sharedParamPath);

                    // 3. Đọc tọa độ 2 điểm chân tường và ghi vào các parameter
                    StringBuilder summary = new StringBuilder();
                    int updatedCount = 0;

                    foreach (Wall wall in walls)
                    {
                        if (wall.Location is not LocationCurve locCurve)
                        {
                            continue;
                        }

                        XYZ p1 = locCurve.Curve.GetEndPoint(0);
                        XYZ p2 = locCurve.Curve.GetEndPoint(1);

                        paramHelper.SetTextParameter(wall, "ElementID", wall.Id.Value.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_X1", p1.X.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_Y1", p1.Y.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_Z1", p1.Z.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_X2", p2.X.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_Y2", p2.Y.ToString(CultureInfo.InvariantCulture));
                        paramHelper.SetTextParameter(wall, "Position_Z2", p2.Z.ToString(CultureInfo.InvariantCulture));

                        updatedCount++;
                        summary.AppendLine($"Wall ID {wall.Id.Value}:");
                        summary.AppendLine($"  P1 = ({p1.X:F6}, {p1.Y:F6}, {p1.Z:F6})");
                        summary.AppendLine($"  P2 = ({p2.X:F6}, {p2.Y:F6}, {p2.Z:F6})");
                    }

                    trans.Commit();

                    if (updatedCount == 0)
                    {
                        TaskDialog.Show("Wall Coordinates", "Không tìm thấy tường hợp lệ có LocationCurve.");
                    }
                    else
                    {
                        TaskDialog.Show(
                            "Wall Coordinates",
                            $"Đã cập nhật {updatedCount} tường:\n\n{summary}");
                    }
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                TaskDialog.Show("Lỗi", ex.Message);
                return Result.Failed;
            }
            finally
            {
                commandData.Application.Application.SharedParametersFilename = previousSharedParamFile;
            }
        }
    }
}
