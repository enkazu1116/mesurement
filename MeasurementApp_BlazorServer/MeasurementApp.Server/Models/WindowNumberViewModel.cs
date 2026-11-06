namespace MeasurementApp.Models
{
    public class WindowNumberViewModel
    {
        public int Id { get; set; }
        public int FloorPlanId { get; set; }
        public int WindowNumber { get; set; }
        public string? ModelNumber { get; set; }

        public int WallNumber { get; set; }
        public int PositionNumber { get; set; }

        public int? PlacementId { get; set; }
        public int LineType { get; set; }
        public int LineNumber { get; set; }

        // 新仕様：5×5マスの外周線配置
        // EdgeType: 1=上, 2=右, 3=下, 4=左
        public int CellRow { get; set; }
        public int CellCol { get; set; }
        public int EdgeType { get; set; }
        public int PositionIndex { get; set; }

        public bool CompleteFlag { get; set; }
        public bool DeleteFlag { get; set; }
    }

    public class WindowItemViewModel
    {
        public List<WindowNumberViewModel> existWindows = new();
        public List<WindowNumberViewModel> addedWindows = new();


        public static bool HasNewPlacement(WindowNumberViewModel w)
            => w.PlacementId.HasValue || (w.Id <= 0 && w.CellRow > 0 && w.CellCol > 0);

        public static bool ShouldUseWindow(WindowNumberViewModel w, bool hasDisabledCells)
            => !w.DeleteFlag && (!hasDisabledCells || HasNewPlacement(w));

        public void fetchItems(FloorPlanViewModel? floorPlans)
        {
            existWindows = floorPlans?.Windows ?? new List<WindowNumberViewModel>();
            addedWindows = new List<WindowNumberViewModel>();

            foreach (var w in existWindows)
            {
                NormalizePlacement(w);
            }
        }

        public static void NormalizePlacement(WindowNumberViewModel w)
        {
            if (w.EdgeType <= 0)
            {
                w.EdgeType = w.LineType > 0 && w.LineType <= 4 ? w.LineType : (w.WallNumber > 0 ? w.WallNumber : 1);
            }

            if (w.PositionIndex <= 0)
            {
                w.PositionIndex = w.PositionNumber > 0 ? w.PositionNumber : 1;
            }

            if (w.CellRow <= 0 || w.CellCol <= 0)
            {
                (w.CellRow, w.CellCol) = GetDefaultCell(w.EdgeType, w.PositionIndex);
            }

            w.EdgeType = Math.Clamp(w.EdgeType, 1, 4);
            w.CellRow = Math.Clamp(w.CellRow, 1, 5);
            w.CellCol = Math.Clamp(w.CellCol, 1, 5);
            w.PositionIndex = Math.Max(w.PositionIndex, 1);

            w.WallNumber = w.EdgeType;
            w.PositionNumber = w.PositionIndex;
            w.LineType = w.EdgeType;
            w.LineNumber = 1;
        }

        private static (int Row, int Col) GetDefaultCell(int edgeType, int positionIndex)
        {
            var pos = Math.Clamp(positionIndex, 1, 5);
            return edgeType switch
            {
                1 => (1, pos),
                2 => (pos, 5),
                3 => (5, pos),
                4 => (pos, 1),
                _ => (1, pos)
            };
        }

        private static bool IsSameLocation(WindowNumberViewModel x, int row, int col, int edgeType, int positionIndex)
        {
            NormalizePlacement(x);
            return x.CellRow == row
                && x.CellCol == col
                && x.EdgeType == edgeType
                && x.PositionIndex == positionIndex;
        }

        public void toggleWindow(int row, int col, int edgeType, int positionIndex)
        {
            var index = existWindows.FindIndex(x => IsSameLocation(x, row, col, edgeType, positionIndex));
            if (index >= 0)
            {
                existWindows[index].DeleteFlag = !existWindows[index].DeleteFlag;
            }
        }

        public void addWindow(int floorPlanId, int row, int col, int edgeType, int positionIndex)
        {
            var index = existWindows.FindIndex(x => IsSameLocation(x, row, col, edgeType, positionIndex));
            if (index >= 0)
            {
                toggleWindow(row, col, edgeType, positionIndex);
                return;
            }

            index = addedWindows.FindIndex(x => IsSameLocation(x, row, col, edgeType, positionIndex));
            if (index >= 0)
            {
                addedWindows.RemoveAt(index);
                return;
            }

            addedWindows.Add(new WindowNumberViewModel
            {
                Id = 0,
                FloorPlanId = floorPlanId,
                WindowNumber = 0,
                WallNumber = edgeType,
                PositionNumber = positionIndex,
                LineType = edgeType,
                LineNumber = 1,
                CellRow = row,
                CellCol = col,
                EdgeType = edgeType,
                PositionIndex = positionIndex,
                CompleteFlag = false,
                DeleteFlag = false
            });
        }

        public bool isExistWindow(int row, int col, int edgeType, int positionIndex)
            => existWindows.Concat(addedWindows).Any(x => IsSameLocation(x, row, col, edgeType, positionIndex) && !x.DeleteFlag);

        public void updateWindowNumber(int entranceRow, int entranceCol, int entranceEdgeType, int entrancePositionIndex, IEnumerable<(int Row, int Col, int EdgeType, int PositionIndex)> orderedEdges)
        {
            foreach (var w in existWindows.Concat(addedWindows))
            {
                NormalizePlacement(w);
            }

            var existEntrance = existWindows.FindIndex(x => IsSameLocation(x, entranceRow, entranceCol, entranceEdgeType, entrancePositionIndex));
            if (existEntrance >= 0)
            {
                existWindows[existEntrance].DeleteFlag = true;
            }

            var addedEntrance = addedWindows.FindIndex(x => IsSameLocation(x, entranceRow, entranceCol, entranceEdgeType, entrancePositionIndex));
            if (addedEntrance >= 0)
            {
                addedWindows.RemoveAt(addedEntrance);
            }

            var all = existWindows.Concat(addedWindows).Where(x => !x.DeleteFlag).ToList();
            var newWinNo = 1;

            foreach (var edge in orderedEdges)
            {
                var w = all.FirstOrDefault(x => IsSameLocation(x, edge.Row, edge.Col, edge.EdgeType, edge.PositionIndex));
                if (w is not null)
                {
                    w.WindowNumber = newWinNo++;
                }
            }
        }
    }
}
