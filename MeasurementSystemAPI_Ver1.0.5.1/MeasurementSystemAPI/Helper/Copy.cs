using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace MeasurementSystemAPI.Helper
{
    public static class Copy
    {
        public static async Task<bool> CopyRoom(ApplicationDbContext _context, string OperatorName, int floorId, int sourceRoomId, int newRoomNumber, bool copyWindowDetail)
        {
            try
            {
                var now = DateTime.Now;

                var sourceRoom = await _context.MRooms
                    .Where(x => x.Id == sourceRoomId && x.DeleteFlag == false)
                    .FirstOrDefaultAsync();

                if (sourceRoom == null)
                {
                    throw new Exception("コピー元の部屋情報が見つかりません。");
                }

                var sourceFloorPlan = await _context.MFloorPlans
                    .Where(x => x.RoomId == sourceRoomId && x.DeleteFlag == false)
                    .FirstOrDefaultAsync();

                if (sourceFloorPlan == null)
                {
                    throw new Exception($"コピー元の窓配置情報が見つかりません。コピー元の部屋ID：{sourceRoomId}");
                }

                var addRoom = new MRoom
                {
                    FloorId = floorId,
                    RoomNumber = newRoomNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = now
                };

                _context.MRooms.Add(addRoom);
                await _context.SaveChangesAsync();

                var addFloorPlan = new MFloorPlan
                {
                    RoomId = addRoom.Id,
                    WallNumber = sourceFloorPlan.WallNumber,
                    EntrancePositionNumber = sourceFloorPlan.EntrancePositionNumber,
                    Name = sourceFloorPlan.Name,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = now
                };

                _context.MFloorPlans.Add(addFloorPlan);
                await _context.SaveChangesAsync();

                await CopyDisabledCellsAsync(_context, OperatorName, sourceFloorPlan.Id, addFloorPlan.Id);
                await CopyWindowNumbersAsync(_context, OperatorName, sourceFloorPlan.Id, addFloorPlan.Id, copyWindowDetail);
                await _context.SaveChangesAsync();
            }
            catch
            {
                return false;
            }

            return true;
        }

        private static async Task CopyDisabledCellsAsync(ApplicationDbContext _context, string OperatorName, int sourceFloorPlanId, int newFloorPlanId)
        {
            var now = DateTime.Now;
            var sourceCells = await _context.TFloorPlanDisabledCells
                .Where(x => x.FloorPlanId == sourceFloorPlanId && x.DeleteFlag == false)
                .ToListAsync();

            foreach (var cell in sourceCells)
            {
                _context.TFloorPlanDisabledCells.Add(new TFloorPlanDisabledCell
                {
                    FloorPlanId = newFloorPlanId,
                    RowNumber = cell.RowNumber,
                    ColNumber = cell.ColNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = now
                });
            }
        }

        private static async Task CopyWindowNumbersAsync(ApplicationDbContext _context, string OperatorName, int sourceFloorPlanId, int newFloorPlanId, bool copyWindowDetail)
        {
            var sourceWindowNumbers = await _context.MWindowNumbers
                .Where(x => x.FloorPlanId == sourceFloorPlanId && x.DeleteFlag == false)
                .OrderBy(x => x.WindowNumber)
                .ToListAsync();

            foreach (var windowNumber in sourceWindowNumbers)
            {
                var now = DateTime.Now;
                var addWindowNumber = new MWindowNumber
                {
                    FloorPlanId = newFloorPlanId,
                    WindowNumber = windowNumber.WindowNumber,
                    WallNumber = windowNumber.WallNumber,
                    PositionNumber = windowNumber.PositionNumber,
                    CompleteFlag = windowNumber.CompleteFlag,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = now
                };

                _context.MWindowNumbers.Add(addWindowNumber);
                await _context.SaveChangesAsync();

                await CopyPlacementAsync(_context, OperatorName, windowNumber.Id, addWindowNumber.Id, windowNumber.WallNumber, windowNumber.PositionNumber);
                await CopyWindowDetailsAsync(_context, OperatorName, windowNumber.Id, addWindowNumber.Id, copyWindowDetail);
            }
        }

        private static async Task CopyPlacementAsync(ApplicationDbContext _context, string OperatorName, int sourceWindowNumberId, int newWindowNumberId, int wallNumber, int positionNumber)
        {
            var now = DateTime.Now;
            var sourcePlacement = await _context.TWindowPlacements
                .Where(x => x.WindowNumberId == sourceWindowNumberId && x.DeleteFlag == false)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (sourcePlacement != null)
            {
                _context.TWindowPlacements.Add(new TWindowPlacement
                {
                    WindowNumberId = newWindowNumberId,
                    CellRow = sourcePlacement.CellRow,
                    CellCol = sourcePlacement.CellCol,
                    EdgeType = sourcePlacement.EdgeType,
                    PositionIndex = sourcePlacement.PositionIndex,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = now
                });
                return;
            }

            _context.TWindowPlacements.Add(CreateFallbackPlacement(newWindowNumberId, wallNumber, positionNumber, OperatorName, now));
        }

        private static async Task CopyWindowDetailsAsync(ApplicationDbContext _context, string OperatorName, int sourceWindowNumberId, int newWindowNumberId, bool copyWindowDetail)
        {
            var sourceWindowDetails = await _context.TWindowDetails
                .Where(x => x.WindowNumberId == sourceWindowNumberId)
                .ToListAsync();

            foreach (var windowDetail in sourceWindowDetails)
            {
                TWindowDetail newDetail;

                if (copyWindowDetail)
                {
                    newDetail = new TWindowDetail(windowDetail);
                    newDetail.Id = 0;
                }
                else
                {
                    newDetail = new TWindowDetail
                    {
                        UpdateUser = OperatorName,
                        UpdateDateTime = DateTime.Now
                    };
                }

                newDetail.WindowNumberId = newWindowNumberId;
                _context.TWindowDetails.Add(newDetail);
            }
        }

        private static TWindowPlacement CreateFallbackPlacement(int windowNumberId, int wallNumber, int positionNumber, string OperatorName, DateTime now)
        {
            var edgeType = ConvertWallNumberToEdgeType(wallNumber);

            return new TWindowPlacement
            {
                WindowNumberId = windowNumberId,
                CellRow = edgeType == 1 ? 1 : edgeType == 3 ? 5 : positionNumber,
                CellCol = edgeType == 2 ? 5 : edgeType == 4 ? 1 : positionNumber,
                EdgeType = edgeType,
                PositionIndex = positionNumber,
                DeleteFlag = false,
                InsertUser = OperatorName,
                InsertDateTime = now,
                UpdateUser = OperatorName,
                UpdateDateTime = now
            };
        }

        private static int ConvertWallNumberToEdgeType(int wallNumber)
        {
            return wallNumber switch
            {
                1 => 1,
                2 => 2,
                3 => 3,
                4 => 4,
                _ => 1
            };
        }
    }
}
