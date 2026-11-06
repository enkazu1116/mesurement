using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MWindowNumberTemplatesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MWindowNumberTemplatesController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MWindowNumberTemplatesController(ApplicationDbContext context, ILogger<MWindowNumberTemplatesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("get-windownumbertemplate")]
        public async Task<WindowNumberViewModel?> GetWindowNumber(int id)
        {
            var windowNumber = await _context.MWindowNumberTemplates
                .Where(x => x.Id == id && x.DeleteFlag == false)
                .Select(x => new WindowNumberViewModel
                {
                    Id = x.Id,
                    FloorPlanId = x.FloorPlanTemplateId,
                    WindowNumber = x.WindowNumber,
                    WallNumber = x.WallNumber,
                    PositionNumber = x.PositionNumber,
                    DeleteFlag = x.DeleteFlag
                })
                .FirstOrDefaultAsync();

            if (windowNumber == null)
            {
                return null;
            }

            var placement = await _context.TWindowPlacementTemplates
                .Where(x => x.WindowNumberTemplateId == id && x.DeleteFlag == false)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            ApplyPlacementToViewModel(windowNumber, placement);
            return windowNumber;
        }

        [HttpPut("edit-windownumbertemplate")]
        public async Task<IActionResult> EditWindowNumber(List<WindowNumberViewModel> model)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                foreach (var putWindow in model)
                {
                    var windowNumber = await _context.MWindowNumberTemplates
                        .Where(w => w.Id == putWindow.Id)
                        .FirstOrDefaultAsync();

                    if (windowNumber == null)
                    {
                        continue;
                    }

                    var normalized = NormalizePlacement(putWindow);

                    windowNumber.WindowNumber = putWindow.WindowNumber;
                    windowNumber.WallNumber = normalized.EdgeType;
                    windowNumber.PositionNumber = normalized.PositionIndex;
                    windowNumber.DeleteFlag = putWindow.DeleteFlag;
                    windowNumber.UpdateDateTime = DateTime.Now;
                    windowNumber.UpdateUser = OperatorName;

                    if (putWindow.DeleteFlag)
                    {
                        await DeletePlacementsAsync(windowNumber.Id);
                    }
                    else
                    {
                        await UpsertPlacementAsync(windowNumber.Id, normalized);
                    }
                }

                await _context.SaveChangesAsync();
                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "窓番号テンプレートの更新に失敗しました。");
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("add-windownumbertemplate")]
        public async Task<IActionResult> AddWindowNumber(List<WindowNumberViewModel> model)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                foreach (var putWindow in model.Where(x => x.DeleteFlag == false))
                {
                    var normalized = NormalizePlacement(putWindow);

                    MWindowNumberTemplate addWindow = new MWindowNumberTemplate
                    {
                        FloorPlanTemplateId = putWindow.FloorPlanId,
                        WindowNumber = putWindow.WindowNumber,
                        WallNumber = normalized.EdgeType,
                        PositionNumber = normalized.PositionIndex,
                        DeleteFlag = putWindow.DeleteFlag,
                        InsertUser = OperatorName,
                        InsertDateTime = DateTime.Now,
                        UpdateUser = OperatorName,
                        UpdateDateTime = DateTime.Now
                    };

                    _context.MWindowNumberTemplates.Add(addWindow);
                    await _context.SaveChangesAsync();

                    await UpsertPlacementAsync(addWindow.Id, normalized);
                    await _context.SaveChangesAsync();

                }
                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "窓番号テンプレートの追加に失敗しました。");
                return BadRequest(ex.Message);
            }
        }

        private async Task DeletePlacementsAsync(int windowNumberId)
        {
            var placements = await _context.TWindowPlacementTemplates
                .Where(x => x.WindowNumberTemplateId == windowNumberId && x.DeleteFlag == false)
                .ToListAsync();

            foreach (var placement in placements)
            {
                placement.DeleteFlag = true;
                placement.UpdateUser = OperatorName;
                placement.UpdateDateTime = DateTime.Now;
            }
        }

        private async Task UpsertPlacementAsync(int windowNumberId, WindowNumberViewModel putWindow)
        {
            if (putWindow.DeleteFlag)
            {
                return;
            }

            var placement = await _context.TWindowPlacementTemplates
                .Where(x => x.WindowNumberTemplateId == windowNumberId && x.DeleteFlag == false)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (placement == null)
            {
                placement = new TWindowPlacementTemplate
                {
                    WindowNumberTemplateId = windowNumberId,
                    CellRow = putWindow.CellRow,
                    CellCol = putWindow.CellCol,
                    EdgeType = putWindow.EdgeType,
                    PositionIndex = putWindow.PositionIndex,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.TWindowPlacementTemplates.Add(placement);
            }
            else
            {
                placement.CellRow = putWindow.CellRow;
                placement.CellCol = putWindow.CellCol;
                placement.EdgeType = putWindow.EdgeType;
                placement.PositionIndex = putWindow.PositionIndex;
                placement.UpdateUser = OperatorName;
                placement.UpdateDateTime = DateTime.Now;
            }
        }

        private static void ApplyPlacementToViewModel(WindowNumberViewModel viewModel, TWindowPlacementTemplate? placement)
        {
            if (placement != null)
            {
                viewModel.PlacementId = placement.Id;
                viewModel.CellRow = placement.CellRow;
                viewModel.CellCol = placement.CellCol;
                viewModel.EdgeType = placement.EdgeType;
                viewModel.PositionIndex = placement.PositionIndex;

                viewModel.WallNumber = placement.EdgeType;
                viewModel.PositionNumber = placement.PositionIndex;
                viewModel.LineType = placement.EdgeType;
                viewModel.LineNumber = 1;
                return;
            }

            var normalized = NormalizePlacement(viewModel);
            viewModel.CellRow = normalized.CellRow;
            viewModel.CellCol = normalized.CellCol;
            viewModel.EdgeType = normalized.EdgeType;
            viewModel.PositionIndex = normalized.PositionIndex;
            viewModel.LineType = normalized.EdgeType;
            viewModel.LineNumber = 1;
            viewModel.PlacementId = null;
        }

        private static WindowNumberViewModel NormalizePlacement(WindowNumberViewModel source)
        {
            var edgeType = source.EdgeType > 0
                ? source.EdgeType
                : source.LineType > 0 && source.LineType <= 4
                    ? source.LineType
                    : source.WallNumber > 0
                        ? source.WallNumber
                        : 1;

            var positionIndex = source.PositionIndex > 0
                ? source.PositionIndex
                : source.PositionNumber > 0
                    ? source.PositionNumber
                    : 1;

            var cellRow = source.CellRow;
            var cellCol = source.CellCol;

            if (cellRow <= 0 || cellCol <= 0)
            {
                switch (edgeType)
                {
                    case 1: // 上
                        cellRow = 1;
                        cellCol = positionIndex;
                        break;
                    case 2: // 右
                        cellRow = positionIndex;
                        cellCol = 5;
                        break;
                    case 3: // 下
                        cellRow = 5;
                        cellCol = positionIndex;
                        break;
                    case 4: // 左
                        cellRow = positionIndex;
                        cellCol = 1;
                        break;
                    default:
                        cellRow = 1;
                        cellCol = positionIndex;
                        edgeType = 1;
                        break;
                }
            }

            return new WindowNumberViewModel
            {
                CellRow = Math.Clamp(cellRow, 1, 5),
                CellCol = Math.Clamp(cellCol, 1, 5),
                EdgeType = Math.Clamp(edgeType, 1, 4),
                PositionIndex = Math.Max(positionIndex, 1)
            };
        }
    }
}
