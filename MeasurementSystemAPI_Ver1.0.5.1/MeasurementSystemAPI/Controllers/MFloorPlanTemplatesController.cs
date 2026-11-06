using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MFloorPlanTemplatesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MFloorPlanTemplatesController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MFloorPlanTemplatesController(ApplicationDbContext context, ILogger<MFloorPlanTemplatesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MFloorPlanTemplates/
        [HttpGet("floorplan-templates")]
        public async Task<ActionResult<List<FloorPlanViewModel>?>> GetFloorPlanTemplates()
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var floorPlanTemplates = await _context.MFloorPlanTemplates
                .Where(f => f.DeleteFlag == false)
                .OrderBy(x => x.Id)
                .Select(x => new FloorPlanViewModel
                {
                    Id = x.Id,
                    RoomId = 0, // Templateでは未使用
                    Name = x.FloorPlanTemplateName,
                    WallNumber = x.WallNumber,
                    EntrancePositionNumber = x.EntrancePositionNumber,
                    DeleteFlag = x.DeleteFlag,
                    InsertUser = x.InsertUser,
                    InsertDateTime = x.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                    UpdateUser = x.UpdateUser,
                    UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                }).ToListAsync();

                if (floorPlanTemplates == null || floorPlanTemplates.Count <= 0)
                {
                    return NotFound();
                }

                foreach (var floorPlanTemplate in floorPlanTemplates)
                {
                    var windows = await _context.MWindowNumberTemplates
                    .Where(wt => wt.FloorPlanTemplateId == floorPlanTemplate.Id && wt.DeleteFlag == false)
                    .OrderBy(wt => wt.WindowNumber)
                    .Select(x => new WindowNumberViewModel
                    {
                        Id = x.Id,
                        FloorPlanId = x.FloorPlanTemplateId,
                        WindowNumber = x.WindowNumber,
                        ModelNumber = "",
                        WallNumber = x.WallNumber,
                        PositionNumber = x.PositionNumber,
                        EdgeType = x.WallNumber,
                        PositionIndex = x.PositionNumber,
                        CellRow = x.WallNumber == 1 ? 1 : x.WallNumber == 3 ? 5 : x.PositionNumber,
                        CellCol = x.WallNumber == 2 ? 5 : x.WallNumber == 4 ? 1 : x.PositionNumber,
                        DeleteFlag = x.DeleteFlag
                    })
                    .ToListAsync();
                    var disabledCells = await GetTemplateDisabledCellsAsync(floorPlanTemplate.Id);
                    await ApplyWindowPlacementTemplatesAsync(windows);

                    if (disabledCells.Any())
                    {
                        windows = windows.Where(x => x.PlacementId.HasValue).ToList();
                    }

                    floorPlanTemplate.Windows = windows;
                    floorPlanTemplate.DisabledCells = disabledCells;
                }

                return Ok(floorPlanTemplates);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/MFloorPlanTemplates/
        [HttpGet("floorplan-template")]
        public async Task<ActionResult<FloorPlanViewModel>> GetFloorPlanTemplates(int id)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var floorPlanTemplate = await _context.MFloorPlanTemplates
                .Where(f => f.DeleteFlag == false && f.Id == id)
                .Select(x => new FloorPlanViewModel
                {
                    Id = x.Id,
                    RoomId = 0, // Templateでは未使用
                    Name = x.FloorPlanTemplateName,
                    WallNumber = x.WallNumber,
                    EntrancePositionNumber = x.EntrancePositionNumber,
                    DeleteFlag = x.DeleteFlag,
                    InsertUser = x.InsertUser,
                    InsertDateTime = x.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                    UpdateUser = x.UpdateUser,
                    UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                }).FirstOrDefaultAsync();

                if (floorPlanTemplate == null)
                {
                    return NotFound();
                }

                var windows = await _context.MWindowNumberTemplates
                .Where(wt => wt.FloorPlanTemplateId == floorPlanTemplate.Id && wt.DeleteFlag == false)
                .OrderBy(wt => wt.WindowNumber)
                .Select(x => new WindowNumberViewModel
                {
                    Id = x.Id,
                    FloorPlanId = x.FloorPlanTemplateId,
                    WindowNumber = x.WindowNumber,
                    ModelNumber = "",
                    WallNumber = x.WallNumber,
                    PositionNumber = x.PositionNumber,
                    DeleteFlag = x.DeleteFlag
                })
                .ToListAsync();

                var disabledCells = await GetTemplateDisabledCellsAsync(floorPlanTemplate.Id);
                    await ApplyWindowPlacementTemplatesAsync(windows);

                    if (disabledCells.Any())
                    {
                        windows = windows.Where(x => x.PlacementId.HasValue).ToList();
                    }

                    floorPlanTemplate.Windows = windows;
                    floorPlanTemplate.DisabledCells = disabledCells;

                return Ok(floorPlanTemplate);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: api/MFloorPlanTemplates/
        [HttpPost("add-floorplantemplate")]
        public async Task<IActionResult> AddFloorPlan(FloorPlanViewModel model)
        {
            FloorPlanViewModel retModel;

            try
            {
                Log.LogCallRequest(this, _logger);

                try
                {
                    MFloorPlanTemplate addTemplate = new ()
                    {
                        WallNumber = model.WallNumber,
                        EntrancePositionNumber = model.EntrancePositionNumber,
                        FloorPlanTemplateName = model.Name,
                        DeleteFlag = false,
                        InsertUser = OperatorName,
                        InsertDateTime = DateTime.Now,
                        UpdateUser = OperatorName,
                        UpdateDateTime = DateTime.Now
                    };

                    _context.Add(addTemplate);
                    await _context.SaveChangesAsync();

                    await ReplaceTemplateDisabledCellsAsync(addTemplate.Id, model.DisabledCells);
                    await _context.SaveChangesAsync();

                    retModel = new FloorPlanViewModel {
                        Id = addTemplate.Id,
                        DeleteFlag = addTemplate.DeleteFlag,
                        InsertUser = addTemplate.InsertUser,
                        InsertDateTime = addTemplate.InsertDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                        UpdateUser = addTemplate.UpdateUser,
                        UpdateDateTime = addTemplate.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                        DisabledCells = model.DisabledCells,
                    };
                }
                catch (Exception ex)
                {
                    return BadRequest();
                }

                return Ok(retModel);
            }
            catch (Exception ex)
            {
                return BadRequest();
            }
        }

        // PUT: api/MFloorPlanTemplates/
        [HttpPut("edit-floorplantemplate")]
        public async Task<IActionResult> EditFloorPlan(FloorPlanViewModel floorPlanParams)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var floorPlanTemplates = await _context.MFloorPlanTemplates
                .Where(w => w.Id == floorPlanParams.Id)
                .FirstOrDefaultAsync();

                if (floorPlanTemplates == null)
                {
                    return NotFound();
                }

                floorPlanTemplates.WallNumber = floorPlanParams.WallNumber;
                floorPlanTemplates.EntrancePositionNumber = floorPlanParams.EntrancePositionNumber;
                floorPlanTemplates.FloorPlanTemplateName = floorPlanParams.Name;
                floorPlanTemplates.UpdateUser = OperatorName;
                floorPlanTemplates.UpdateDateTime = DateTime.Now;

                await ReplaceTemplateDisabledCellsAsync(floorPlanTemplates.Id, floorPlanParams.DisabledCells);

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }

            return Ok("success");
        }


        // PUT: api/MFloorPlanTemplates/
        [HttpPut("delete-floorplantemplate")]
        public async Task<IActionResult> DeleteFloorPlan(int id)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var floorPlanTemplates = await _context.MFloorPlanTemplates
                .Where(w => w.Id == id)
                .FirstOrDefaultAsync();

                if (floorPlanTemplates == null)
                {
                    return NotFound();
                }

                floorPlanTemplates.DeleteFlag = true;
                floorPlanTemplates.UpdateUser = OperatorName;
                floorPlanTemplates.UpdateDateTime = DateTime.Now;

                var disabledCells = await _context.TFloorPlanTemplateDisabledCells
                    .Where(x => x.FloorPlanTemplateId == floorPlanTemplates.Id && x.DeleteFlag == false)
                    .ToListAsync();

                foreach (var cell in disabledCells)
                {
                    cell.DeleteFlag = true;
                    cell.UpdateUser = OperatorName;
                    cell.UpdateDateTime = DateTime.Now;
                }

                var windowTemplates = await _context.MWindowNumberTemplates
                    .Where(x => x.FloorPlanTemplateId == floorPlanTemplates.Id && x.DeleteFlag == false)
                    .ToListAsync();

                foreach (var windowTemplate in windowTemplates)
                {
                    windowTemplate.DeleteFlag = true;
                    windowTemplate.UpdateUser = OperatorName;
                    windowTemplate.UpdateDateTime = DateTime.Now;

                    var placements = await _context.TWindowPlacementTemplates
                        .Where(x => x.WindowNumberTemplateId == windowTemplate.Id && x.DeleteFlag == false)
                        .ToListAsync();

                    foreach (var placement in placements)
                    {
                        placement.DeleteFlag = true;
                        placement.UpdateUser = OperatorName;
                        placement.UpdateDateTime = DateTime.Now;
                    }
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }

            return Ok("success");
        }

        private async Task<List<DisabledCellViewModel>> GetTemplateDisabledCellsAsync(int floorPlanTemplateId)
        {
            return await _context.TFloorPlanTemplateDisabledCells
                .Where(x => x.FloorPlanTemplateId == floorPlanTemplateId && x.DeleteFlag == false)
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
        }

        private async Task ReplaceTemplateDisabledCellsAsync(int floorPlanTemplateId, List<DisabledCellViewModel> disabledCells)
        {
            var currentCells = await _context.TFloorPlanTemplateDisabledCells
                .Where(x => x.FloorPlanTemplateId == floorPlanTemplateId && x.DeleteFlag == false)
                .ToListAsync();

            foreach (var cell in currentCells)
            {
                cell.DeleteFlag = true;
                cell.UpdateUser = OperatorName;
                cell.UpdateDateTime = DateTime.Now;
            }

            foreach (var cell in (disabledCells ?? new List<DisabledCellViewModel>()).Where(x => x.DeleteFlag == false))
            {
                _context.TFloorPlanTemplateDisabledCells.Add(new TFloorPlanTemplateDisabledCell
                {
                    FloorPlanTemplateId = floorPlanTemplateId,
                    RowNumber = cell.RowNumber,
                    ColNumber = cell.ColNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                });
            }
        }

        private async Task ApplyWindowPlacementTemplatesAsync(List<WindowNumberViewModel> windows)
        {
            var windowIds = windows.Select(x => x.Id).ToList();

            if (windowIds.Count == 0)
            {
                return;
            }

            var placements = (await _context.TWindowPlacementTemplates
                .Where(x => windowIds.Contains(x.WindowNumberTemplateId) && x.DeleteFlag == false)
                .ToListAsync())
                .GroupBy(x => x.WindowNumberTemplateId)
                .Select(g => g.OrderByDescending(x => x.Id).First())
                .ToList();

            foreach (var window in windows)
            {
                var placement = placements.FirstOrDefault(x => x.WindowNumberTemplateId == window.Id);

                if (placement == null)
                {
                    window.PlacementId = null;
                    window.LineType = ConvertWallNumberToLineType(window.WallNumber);
                    window.LineNumber = 1;
                    window.EdgeType = window.WallNumber;
                    window.PositionIndex = window.PositionNumber;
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
        }

        private static int ConvertWallNumberToLineType(int wallNumber)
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
