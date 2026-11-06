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
    public class MRoomsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MRolesController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MRoomsController(ApplicationDbContext context, ILogger<MRolesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // POST: api/MRooms
        [HttpPost("add-room")]
        public async Task<ActionResult<RoomViewModel?>> AddRoom(int floorId, int roomNumber, int floorPlanTemplateId)
        {
            RoomViewModel? retRoom = null;

            try
            {
                Log.LogCallRequest(this, _logger);

                // 追加する部屋情報を作成
                MRoom? addRoom = new MRoom
                {
                    FloorId = floorId,
                    RoomNumber = roomNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addRoom);
                await _context.SaveChangesAsync();

                // 追加した部屋情報を戻り値で返す
                retRoom = new()
                {
                    Id = addRoom.Id,
                    RoomNumber = addRoom.RoomNumber,
                    UpdateDateTime = addRoom.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                };

                // 指定のテンプレートを適用
                var floorPlanTemplate = await _context.MFloorPlanTemplates
                .Where(x => x.Id == floorPlanTemplateId)
                .FirstOrDefaultAsync();

                MFloorPlan addFloorPlan = new MFloorPlan
                {
                    RoomId = addRoom.Id,
                    WallNumber = floorPlanTemplate != null ? floorPlanTemplate.WallNumber : 1,
                    EntrancePositionNumber = floorPlanTemplate != null ? floorPlanTemplate.EntrancePositionNumber : 1,
                    Name = floorPlanTemplate != null ? floorPlanTemplate.FloorPlanTemplateName : "",
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addFloorPlan);
                await _context.SaveChangesAsync();

                await CopyTemplateDisabledCellsAsync(floorPlanTemplateId, addFloorPlan.Id);

                var windowTemplates = await _context.MWindowNumberTemplates
                    .Where(x => x.FloorPlanTemplateId == floorPlanTemplateId && x.DeleteFlag == false)
                    .ToListAsync();

                if (windowTemplates != null && windowTemplates.Count > 0)
                {
                    foreach (var item in windowTemplates)
                    {
                        // テンプレート情報を元に窓情報を作成
                        MWindowNumber addWindow = new MWindowNumber
                        {
                            FloorPlanId = addFloorPlan.Id,
                            WindowNumber = item.WindowNumber,
                            WallNumber = item.WallNumber,
                            PositionNumber = item.PositionNumber,
                            DeleteFlag = false,
                            InsertUser = OperatorName,
                            InsertDateTime = DateTime.Now,
                            UpdateUser = OperatorName,
                            UpdateDateTime = DateTime.Now
                        };

                        _context.Add(addWindow);
                        await _context.SaveChangesAsync();

                        await CopyTemplatePlacementAsync(item.Id, addWindow.Id);

                        // 対になる窓詳細(計測)情報を作成
                        TWindowDetail newDetail = new TWindowDetail
                        {
                            WindowNumberId = addWindow.Id,
                            UpdateUser = OperatorName,
                            UpdateDateTime = DateTime.Now
                        };

                        _context.TWindowDetails.Add(newDetail);
                        await _context.SaveChangesAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest();

            }

            return Ok(retRoom);
        }

        // POST: api/MRooms
        [HttpPost("insert-room-before")]
        public async Task<ActionResult<bool>> InsertRoomBefore(int floorId, int insertRoomNumber, int floorPlanTemplateId)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // 挿入する部屋以降の番号がスライドされる部屋情報を取得
                var slideRooms = await _context.MRooms
                .Where(x => x.RoomNumber >= insertRoomNumber && x.FloorId == floorId && x.DeleteFlag == false)
                .ToListAsync();

                // 挿入する部屋情報を作成
                MRoom? addRoom = new MRoom
                {
                    FloorId = floorId,
                    RoomNumber = insertRoomNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addRoom);
                await _context.SaveChangesAsync();

                // 間取り情報を作成・追加
                var floorPlanTemplate = await _context.MFloorPlanTemplates
                .Where(x => x.Id == floorPlanTemplateId)
                .FirstOrDefaultAsync();

                MFloorPlan addFloorPlan = new MFloorPlan
                {
                    RoomId = addRoom.Id,
                    WallNumber = floorPlanTemplate != null ? floorPlanTemplate.WallNumber : 1,
                    EntrancePositionNumber = floorPlanTemplate != null ? floorPlanTemplate.EntrancePositionNumber : 1,
                    Name = floorPlanTemplate != null ? floorPlanTemplate.FloorPlanTemplateName : "",
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addFloorPlan);
                await _context.SaveChangesAsync();

                foreach (var room in slideRooms)
                {   // 挿入した部屋より番号が大きい部屋番号を＋１する
                    room.RoomNumber += 1;
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return BadRequest();
            }
            return Ok("success");

        }

        // POST: api/MRooms
        [HttpPost("copy-room-append")]
        public async Task<ActionResult<bool>> CopyRoomAppend(int floorId, int sourceRoomId, int newRoomNumber)
        {
            Log.LogCallRequest(this, _logger);

            bool ret;
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    ret = await CopyRoom(floorId, sourceRoomId, newRoomNumber);
                    if (!ret)
                    {
                        throw (new Exception("CopyRoom Error"));
                    }

                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return BadRequest();
                }
            }

            return ret;
        }

        // POST: api/MRooms
        [HttpPost("copy-room-insertbefore")]
        public async Task<ActionResult<bool>> CopyRoomInsertBefore(int floorId, int sourceRoomId, int newRoomNumber, int anchorRoomNumber)
        {
            Log.LogCallRequest(this, _logger);

            bool ret;
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    // 挿入する部屋以降の番号がスライドされる部屋情報を取得
                    var slideRooms = await _context.MRooms
                    .Where(x => x.RoomNumber >= anchorRoomNumber && x.FloorId == floorId && x.DeleteFlag == false)
                    .ToListAsync();

                    ret = await CopyRoom(floorId, sourceRoomId, newRoomNumber);
                    if (!ret)
                    {
                        throw (new Exception("CopyRoom Error"));
                    }

                    // 挿入した部屋より番号が大きい部屋番号を＋１する
                    foreach (var room in slideRooms)
                    {
                        room.RoomNumber += 1;
                    }

                    await _context.SaveChangesAsync();
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return BadRequest();
                }
            }

            return ret;
        }

        // PUT: api/MRooms
        [HttpPut("edit-room")]
        public async Task<ActionResult<bool>> EditRoom(RoomViewModel model)
        {
            Log.LogCallRequest(this, _logger);

            MRoom? roomTarget;
            try
            {
                roomTarget = await _context.MRooms
                .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                return NotFound();
            }

            if (roomTarget == null)
            {
                return NotFound();
            }

            roomTarget.RoomNumber = model.RoomNumber;
            DateTime dateTime = DateTime.Now;
            roomTarget.UpdateDateTime = dateTime;

            await _context.SaveChangesAsync();

            return CreatedAtAction("PostRoom", true);
        }

        // DELETE: api/MRooms
        [HttpPut("delete-room")]
        public async Task<ActionResult<bool>> DeleteRoom(int roomId)
        {
            Log.LogCallRequest(this, _logger);

            var mRoom = await _context.MRooms.FindAsync(roomId);
            if (mRoom == null)
            {
                return NotFound();
            }

            mRoom.DeleteFlag = true;
            mRoom.UpdateUser = OperatorName;
            mRoom.UpdateDateTime = DateTime.Now;

            await _context.SaveChangesAsync();

            return true;
        }

        private async Task<bool> CopyRoom(int floorId, int sourceRoomId, int newRoomNumber)
        {
            return await Copy.CopyRoom(_context, OperatorName, floorId, sourceRoomId, newRoomNumber, true);
        }

        private async Task CopyTemplateDisabledCellsAsync(int floorPlanTemplateId, int floorPlanId)
        {
            var cells = await _context.TFloorPlanTemplateDisabledCells
                .Where(x => x.FloorPlanTemplateId == floorPlanTemplateId && x.DeleteFlag == false)
                .ToListAsync();

            foreach (var cell in cells)
            {
                _context.TFloorPlanDisabledCells.Add(new TFloorPlanDisabledCell
                {
                    FloorPlanId = floorPlanId,
                    RowNumber = cell.RowNumber,
                    ColNumber = cell.ColNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }

        private async Task CopyTemplatePlacementAsync(int windowNumberTemplateId, int windowNumberId)
        {
            var placement = await _context.TWindowPlacementTemplates
                .Where(x => x.WindowNumberTemplateId == windowNumberTemplateId && x.DeleteFlag == false)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (placement == null)
            {
                return;
            }

            _context.TWindowPlacements.Add(new TWindowPlacement
            {
                WindowNumberId = windowNumberId,
                CellRow = placement.CellRow,
                CellCol = placement.CellCol,
                EdgeType = placement.EdgeType,
                PositionIndex = placement.PositionIndex,
                DeleteFlag = false,
                InsertUser = OperatorName,
                InsertDateTime = DateTime.Now,
                UpdateUser = OperatorName,
                UpdateDateTime = DateTime.Now
            });

            await _context.SaveChangesAsync();
        }

    }
}
