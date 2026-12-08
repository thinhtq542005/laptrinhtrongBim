using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace ClassLibrary2
{
    internal class WallSelectionHelper
    {
        private readonly UIDocument _uidoc;
        private readonly Document _doc;

        public WallSelectionHelper(UIDocument uidoc, Document doc)
        {
            _uidoc = uidoc;
            _doc = doc;
        }

        public List<Wall> GetSelectedWalls()
        {
            List<Wall> walls = new List<Wall>();
            ICollection<ElementId> selectedIds = _uidoc.Selection.GetElementIds();

            foreach (ElementId id in selectedIds)
            {
                if (_doc.GetElement(id) is Wall wall)
                {
                    walls.Add(wall);
                }
            }

            if (walls.Count > 0)
            {
                return walls;
            }

            try
            {
                IList<Reference> pickedRefs = _uidoc.Selection.PickObjects(
                    ObjectType.Element,
                    new WallSelectionFilter(),
                    "Chọn các tường cần ghi thông tin tọa độ");

                foreach (Reference r in pickedRefs)
                {
                    if (_doc.GetElement(r) is Wall wall)
                    {
                        walls.Add(wall);
                    }
                }
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return new List<Wall>();
            }

            return walls;
        }

        private sealed class WallSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem) => elem is Wall;

            public bool AllowReference(Reference reference, XYZ position) => false;
        }
    }
}
