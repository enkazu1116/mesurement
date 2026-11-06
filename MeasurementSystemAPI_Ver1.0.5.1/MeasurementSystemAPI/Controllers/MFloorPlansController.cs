using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MFloorPlanController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MFloorPlanController> _logger;

        public MFloorPlanController(ApplicationDbContext context, ILogger<MFloorPlanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MFloorPlans/floorplans-room?roomId=1
        [HttpGet("floorplans-room")]
        public async Task<ActionResult<FloorPlanViewModel>> GetFloorPlansOfRoom(int roomId)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var mFloorPlan = await _context.MFloorPlans
                    .Where(s => s.RoomId == roomId && s.DeleteFlag == false)
                    .Select(x => new FloorPlanViewModel
                    {
                        Id = x.Id,
                        RoomId = x.RoomId,
                        Name = x.Name,
                        WallNumber = x.WallNumber,
                        EntrancePositionNumber = x.EntrancePositionNumber,
                        DeleteFlag = x.DeleteFlag,
                        InsertUser = x.InsertUser,
                        InsertDateTime = x.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                        UpdateUser = x.UpdateUser,
                        UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                    })
                    .SingleOrDefaultAsync();

                if (mFloorPlan == null)
                {
                    return NotFound();
                }

                var windows = await _context.MWindowNumbers
                    .Join(_context.TWindowDetails, wnd => wnd.Id, detail => detail.WindowNumberId, (wnd, detail) => new { wnd, detail })
                    .Where(w => w.wnd.FloorPlanId == mFloorPlan.Id && w.wnd.DeleteFlag == false)
                    .OrderBy(w => w.wnd.WindowNumber)
                    .Select(x => new WindowNumberViewModel
                    {
                        Id = x.wnd.Id,
                        FloorPlanId = x.wnd.FloorPlanId,
                        WindowNumber = x.wnd.WindowNumber,
                        ModelNumber = x.detail.ModelNumber ?? "",
                        WallNumber = x.wnd.WallNumber,
                        PositionNumber = x.wnd.PositionNumber,
                        LineType = x.wnd.WallNumber == 1 ? 1 : x.wnd.WallNumber == 2 ? 2 : x.wnd.WallNumber == 3 ? 3 : x.wnd.WallNumber == 4 ? 4 : 1,
                        LineNumber = 1,
                        EdgeType = x.wnd.WallNumber,
                        PositionIndex = x.wnd.PositionNumber,
                        CellRow = x.wnd.WallNumber == 1 ? 1 : x.wnd.WallNumber == 3 ? 5 : x.wnd.PositionNumber,
                        CellCol = x.wnd.WallNumber == 2 ? 5 : x.wnd.WallNumber == 4 ? 1 : x.wnd.PositionNumber,
                        CompleteFlag = x.wnd.CompleteFlag,
                        DeleteFlag = x.wnd.DeleteFlag
                    })
                    .ToListAsync();

                var windowIds = windows.Select(x => x.Id).ToList();
                var placements = (await _context.TWindowPlacements
                    .Where(x => windowIds.Contains(x.WindowNumberId) && x.DeleteFlag == false)
                    .ToListAsync())
                    .GroupBy(x => x.WindowNumberId)
                    .Select(g => g.OrderByDescending(x => x.Id).First())
                    .ToList();

                foreach (var window in windows)
                {
                    var placement = placements.FirstOrDefault(x => x.WindowNumberId == window.Id);
                    if (placement == null)
                    {
                        continue;
                    }

                    window.PlacementId = placement.Id;
                    window.CellRow = placement.CellRow;
                    window.CellCol = placement.CellCol;
                    window.EdgeType = placement.EdgeType;
                    window.PositionIndex = placement.PositionIndex;
                    window.LineType = placement.EdgeType;
                    window.LineNumber = 1;
                    window.PositionNumber = placement.PositionIndex;
                    window.WallNumber = placement.EdgeType;
                }

                mFloorPlan.Windows = windows;
                mFloorPlan.DisabledCells = await _context.TFloorPlanDisabledCells
                    .Where(x => x.FloorPlanId == mFloorPlan.Id && x.DeleteFlag == false)
                    .OrderBy(x => x.RowNumber)
                    .ThenBy(x => x.ColNumber)
                    .Select(x => new DisabledCellViewModel
                    {
                        Id = x.Id,
                        RowNumber = x.RowNumber,
                        ColNumber = x.ColNumber,
                        DeleteFlag = x.DeleteFlag
                    })
                    .ToListAsync();

                return Ok(mFloorPlan);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "部屋の間取り取得に失敗しました。");
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/MFloorPlan/edit-floorplan
        [HttpPut("edit-floorplan")]
        public async Task<IActionResult> PutFloorPlan(FloorPlanViewModel floorPlanParams)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var floorPlan = await _context.MFloorPlans
                    .Where(w => w.Id == floorPlanParams.Id)
                    .FirstOrDefaultAsync();

                if (floorPlan == null)
                {
                    return NotFound();
                }

                floorPlan.WallNumber = floorPlanParams.WallNumber;
                floorPlan.EntrancePositionNumber = floorPlanParams.EntrancePositionNumber;
                floorPlan.Name = floorPlanParams.Name;
                floorPlan.UpdateUser = floorPlanParams.UpdateUser;
                floorPlan.UpdateDateTime = DateTime.Now;

                await ReplaceDisabledCellsAsync(floorPlan.Id, floorPlanParams.DisabledCells, floorPlanParams.UpdateUser);

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "間取り更新に失敗しました。");
                return BadRequest(ex.Message);
            }

            return Ok("success");
        }

        private async Task ReplaceDisabledCellsAsync(int floorPlanId, List<DisabledCellViewModel> disabledCells, string? updateUser)
        {
            var operatorName = string.IsNullOrWhiteSpace(updateUser) ? "system" : updateUser;

            var currentCells = await _context.TFloorPlanDisabledCells
                .Where(x => x.FloorPlanId == floorPlanId && x.DeleteFlag == false)
                .ToListAsync();

            foreach (var cell in currentCells)
            {
                cell.DeleteFlag = true;
                cell.UpdateUser = operatorName;
                cell.UpdateDateTime = DateTime.Now;
            }

            foreach (var cell in (disabledCells ?? new List<DisabledCellViewModel>()).Where(x => x.DeleteFlag == false))
            {
                _context.TFloorPlanDisabledCells.Add(new TFloorPlanDisabledCell
                {
                    FloorPlanId = floorPlanId,
                    RowNumber = cell.RowNumber,
                    ColNumber = cell.ColNumber,
                    DeleteFlag = false,
                    InsertUser = operatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = operatorName,
                    UpdateDateTime = DateTime.Now
                });
            }
        }

    }
}
