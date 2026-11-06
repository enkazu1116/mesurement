using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp;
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
    public class MFloorsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MFloorsController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MFloorsController(ApplicationDbContext context, ILogger<MFloorsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MFloors/
        [HttpGet("floors-building")]
        public async Task<ActionResult<List<FloorViewModel?>>> GetFloorsOfBuilding(int buildingId)
        {
            List<FloorViewModel>? floors = null;
            try
            {
                Log.LogCallRequest(this, _logger);

                var mfloors = await _context.MFloors
                .Include(f => f.MRooms)
                .Where(f => f.BuildingId == buildingId && f.DeleteFlag == false)
                .OrderBy(f => f.FloorNumber)
                .ToListAsync();

                if (mfloors == null)
                {
                    return NotFound();
                }

                floors = mfloors.Select(floor => new FloorViewModel
                {
                    Id = floor.Id,
                    FloorNumber = floor.FloorNumber,
                    UpdateDateTime = floor.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                    Rooms = floor.MRooms
                        .Where(r => r.DeleteFlag == false)
                        .OrderBy(r => r.RoomNumber)
                        .Select(r => new RoomViewModel
                        {
                            Id = r.Id,
                            RoomNumber = r.RoomNumber,
                            UpdateDateTime = r.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss"),
                        }).ToList()
                }).ToList();

                foreach (var floor in floors)
                {
                    foreach (var room in floor.Rooms)
                    {
                        var floorPlan = await _context.MFloorPlans
                            .Where(f => f.RoomId == room.Id && f.DeleteFlag == false)
                            .FirstOrDefaultAsync();

                        if (floorPlan == null)
                        {
                            continue;
                        }

                        var windows = await _context.MWindowNumbers
                            .Where(w => w.FloorPlanId == floorPlan.Id && w.DeleteFlag == false)
                            .ToListAsync();

                        if (windows == null)
                        {
                            room.WindowNum = 0;
                            room.CompleteNum = 0;
                            continue;
                        }

                        room.WindowNum = windows.Count;
                        room.CompleteNum = windows
                            .Where(w => w.CompleteFlag == true)
                            .Count();
                    }
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            try
            {
                // PDFの有無を設定
                foreach (var floor in floors)
                {
                    var pdf = await _context.TFloorPdfs
                        .Where(p => p.FloorId == floor.Id && p.DeleteFlag == false)
                        .FirstOrDefaultAsync();

                    if (pdf == null)
                    {
                        continue;
                    }

                    floor.HasPdf = true;
                    floor.OriginalFilename = pdf.OriginalFilename;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                // ログしてエラー扱いにはしない
            }

            return Ok(floors);
        }

        // POST: api/MFloors/
        [HttpPost("add-floor")]
        public async Task<ActionResult<bool>> AddFloor(int buildingId, int floorNumber)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // 追加する部屋情報を作成
                MFloor? addFloor = new MFloor
                {
                    BuildingId = buildingId,
                    FloorNumber = floorNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addFloor);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }

            return Ok("success");
        }

        // POST: api/MFloors
        [HttpPost("copy-floor-append")]
        public async Task<ActionResult<bool>> CopyFloorAppend(int sourceFloorId, int newFloorNumber, bool copyRooms, bool renumberRooms)
        {
            Log.LogCallRequest(this, _logger);

            MFloor? floorTarget;
            bool ret;
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    ret = await CopyFloor(sourceFloorId, newFloorNumber);
                    if (!ret)
                    {
                        throw (new Exception("CopyFloor Error"));
                    }

                    transaction.Commit();

                }
                catch (Exception ex)
                {
                    _logger.LogError(ex.Message);
                    return NotFound();
                }
            }

            return CreatedAtAction("copy-floor-append", true);
        }

        // POST: api/MFloors
        [HttpPost("copy-floor-insertbefore")]
        public async Task<ActionResult<bool>> CopyFloorInsertBefore(int buildingId, int sourceFloorId, int newFloorNumber, int anchorFloorNumber, bool copyRooms, bool renumberRooms)
        {
            Log.LogCallRequest(this, _logger);

            MFloor? floorTarget;
            bool ret;
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    // 挿入する階層以降の番号がスライドされる階層情報を取得
                    var slideFloors = await _context.MFloors
                    .Where(x => x.FloorNumber >= anchorFloorNumber && x.BuildingId == buildingId && x.DeleteFlag == false)
                    .ToListAsync();

                    // 階層を複写
                    ret = await CopyFloor(sourceFloorId, newFloorNumber);
                    if (!ret)
                    {
                        throw (new Exception("CopyFloor Error"));
                    }

                    // 挿入した部屋より番号が大きい部屋番号を＋１する
                    foreach (var floor in slideFloors)
                    {
                        floor.FloorNumber += 1;
                    }

                    await _context.SaveChangesAsync();
                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex.Message);
                    return NotFound();
                }
            }

            return CreatedAtAction("copy-floor-insertbefore", true);
        }

        // POST: api/MFloors
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost("edit-floor")]
        public async Task<ActionResult<bool>> EditFloor(FloorViewModel model)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                MFloor? floorTarget;
                try
                {
                    floorTarget = await _context.MFloors
                    .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();
                }
                catch (Exception ex)
                {
                    return NotFound();
                }

                if (floorTarget == null)
                {
                    return NotFound();
                }

                floorTarget.FloorNumber = model.FloorNumber;
                DateTime dateTime = DateTime.Now;
                floorTarget.UpdateDateTime = dateTime;

                await _context.SaveChangesAsync();

                return CreatedAtAction("PostBuilding", true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }
        }

        // PUT: api/MFloors/
        [HttpPut("delete-floor")]
        public async Task<ActionResult<bool>> DeleteFloor(int floorId)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var mFloor = await _context.MFloors.FindAsync(floorId);
                if (mFloor == null)
                {
                    return NotFound();
                }

                mFloor.DeleteFlag = true;
                mFloor.UpdateUser = OperatorName;
                mFloor.UpdateDateTime = DateTime.Now;

                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }

        }

        private async Task<bool> CopyFloor(int floorId, int newFloorNumber)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var souceFloor = await _context.MFloors
                .Where(x => x.Id == floorId)
                .FirstOrDefaultAsync();

                if (souceFloor == null)
                {
                    throw (new Exception("コピー元の階層情報が見つかりません。"));
                }

                // コピー先の階層情報を作成
                MFloor? addFloor = new MFloor
                {
                    BuildingId = souceFloor.BuildingId,
                    FloorNumber = newFloorNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addFloor);
                await _context.SaveChangesAsync();

                // コピー元階層の部屋情報を取得
                var sourceRooms = await _context.MRooms
                .Where(x => x.FloorId == floorId && x.DeleteFlag == false)
                .ToListAsync();

                if (sourceRooms == null || sourceRooms.Count <= 0)
                {   // 部屋情報がない場合は、階層だけ追加して正常終了
                    return true;
                }

                foreach (var sourceRoom in sourceRooms)
                {
                    int newRoomNumber = (sourceRoom.RoomNumber - (souceFloor.FloorNumber * 100)) + (newFloorNumber * 100);

                    if (!await Copy.CopyRoom(_context, OperatorName, addFloor.Id, sourceRoom.Id, newRoomNumber, true))
                    {
                        throw new Exception("部屋情報の複製に失敗しました。");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return false;
            }

            return true;
        }
    }
}
