using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Policy;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MBuildingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MBuildingsController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MBuildingsController(ApplicationDbContext context, ILogger<MBuildingsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MBuildings/
        [HttpGet("buildings-site")]
        public async Task<ActionResult<List<BuildingViewModel>>> GetBuildingsOfSite(int siteId)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                var mBuilding = await _context.MBuildings
                    .Where(s => s.SiteId == siteId && s.DeleteFlag == false)
                    .Select(x => new BuildingViewModel
                    {
                        Id = x.Id,
                        BuildingNumber = x.BuildingNumber,
                        BuildingName = x.BuildingName,
                        UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss")
                    })
                    .OrderBy(x => x.BuildingNumber)
                    .ToListAsync();

                if (mBuilding == null)
                {
                    _logger.LogTrace($"Success:GetMBuildings\tNot found");
                    return NotFound();
                }

                _logger.LogTrace($"Success:GetMBuildings\tCount:{mBuilding.Count}");
                _logger.LogTrace("List内容(JSON):{0}", System.Text.Json.JsonSerializer.Serialize(mBuilding));

                return mBuilding;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest();
            }
        }

        // POST: api/MBuildings/
        [HttpPost("add-building")]
        public async Task<ActionResult<bool>> AddBuilding(int siteId, int buildingNumber, string? buildingName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // 追加する棟情報を作成
                MBuilding? addBuilding = new MBuilding
                {
                    SiteId = siteId,
                    BuildingNumber = buildingNumber,
                    BuildingName = buildingName,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addBuilding);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            return Ok("success");
        }

        // POST: api/MBuildings
        [HttpPost("insert-building-before")]
        public async Task<ActionResult<bool>> InsertBuildingBefore(int buildingId, int insertBuildingNumber, string insertBuildingName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                if (string.IsNullOrEmpty(insertBuildingName))
                {
                    return BadRequest("棟名が指定されていません。");
                }

                // 挿入する棟以降の番号がスライドされる棟情報を取得
                var slideBuildings = await _context.MBuildings
                    .Where(x => x.BuildingNumber >= insertBuildingNumber && x.Id == buildingId && x.DeleteFlag == false)
                    .ToListAsync();

                // 同じ棟番号がある場合はその棟以降の番号をスライドする
                // 同じ棟番号がない場合は、挿入するだけ
                var slideNumber = slideBuildings.Where(x => x.BuildingNumber == insertBuildingNumber && x.DeleteFlag == false).Any();

                // 挿入する棟情報を作成
                MBuilding? addBuilding = new MBuilding
                {
                    BuildingName = insertBuildingName,
                    BuildingNumber = insertBuildingNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now
                };

                _context.Add(addBuilding);
                await _context.SaveChangesAsync();

                if (slideNumber)
                {
                    foreach (var building in slideBuildings)
                    {   // 挿入した棟より番号が大きい棟番号を＋１する
                        building.BuildingNumber += 1;
                    }
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
            return Ok("success");

        }

        // POST: api/MBuildings
        [HttpPost("copy-building-append")]
        public async Task<ActionResult<bool>> CopyBuildingAppend(int sourceBuildingId, int newBuildingNumber, string newBuildingName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                bool ret;
                using (var transaction = _context.Database.BeginTransaction())
                {
                    try
                    {
                        ret = await CopyBuilding(sourceBuildingId, newBuildingNumber, newBuildingName);
                        if (!ret)
                        {
                            throw (new Exception("CopyBuilding Error"));
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex.Message);
                        transaction.Rollback();
                        return BadRequest(ex.Message);
                    }
                }

                return ret;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return false;
            }
        }

        // POST: api/MBuildings
        [HttpPost("copy-building-insertbefore")]
        public async Task<ActionResult<bool>> CopyBuildingInsertBefore(int sourceBuildingId, int newBuildingNumber, int anchorBuildingNumber, string newBuildingName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                bool ret;
                using (var transaction = _context.Database.BeginTransaction())
                {
                    try
                    {
                        // 挿入する棟以降の番号がスライドされる棟情報を取得
                        var slideBuildings = await _context.MBuildings
                            .Where(x => x.BuildingNumber >= anchorBuildingNumber && x.Id == sourceBuildingId && x.DeleteFlag == false)
                            .ToListAsync();

                        ret = await CopyBuilding(sourceBuildingId, newBuildingNumber, newBuildingName);
                        if (!ret)
                        {
                            throw (new Exception("棟のコピーに失敗しました。"));
                        }

                        // 挿入した棟より番号が大きい棟番号を＋１する
                        foreach (var room in slideBuildings)
                        {
                            room.BuildingNumber += 1;
                        }

                        await _context.SaveChangesAsync();
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex.Message);
                        transaction.Rollback();
                        return BadRequest(ex.Message);
                    }
                }

                return ret;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return false;
            }
        }


        private async Task<bool> CopyBuilding(int sourceBuildingId, int newBuildingNumber, string newBuildingName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                // コピー元の棟情報を取得
                var sourceBuilding = await _context.MBuildings
                    .Where(x => x.Id == sourceBuildingId)
                    .FirstOrDefaultAsync();

                if (sourceBuilding == null)
                {
                    throw (new Exception("コピー元の階層情報が見つかりません。"));
                }

                var dtNow = DateTime.Now;

                // コピー先の部屋情報を作成
                MBuilding? addBuilding = new MBuilding
                {
                    SiteId = sourceBuilding.SiteId,
                    BuildingName = newBuildingName,
                    BuildingNumber = newBuildingNumber,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = dtNow,
                    UpdateUser = OperatorName,
                    UpdateDateTime = dtNow
                };

                _context.Add(addBuilding);
                await _context.SaveChangesAsync();

                ///////////////////////////////////////////////////////
                // コピー元の棟に属する階層、部屋、窓配置情報を複製
                ///////////////////////////////////////////////////////
                // コピー元の棟情報を取得
                var floors = await _context.MFloors
                    .Where(f => f.BuildingId == sourceBuilding.Id && f.DeleteFlag == false)
                    .ToListAsync();

                if (floors == null || floors.Count == 0)
                {   // 階層情報がない場合、複製対象がないので終了
                    return true;
                }

                // コピー先の階層情報を作成
                foreach (MFloor floor in floors)
                {
                    MFloor newfloor = new MFloor
                    {
                        BuildingId = addBuilding.Id,
                        FloorNumber = floor.FloorNumber,
                        DeleteFlag = false,
                        InsertUser = OperatorName,
                        InsertDateTime = dtNow,
                        UpdateUser = OperatorName,
                        UpdateDateTime = dtNow,
                    };

                    _context.Add(newfloor);
                    await _context.SaveChangesAsync();

                    // 階層に属する部屋情報を取得
                    var rooms = await _context.MRooms
                        .Where(r => r.FloorId == floor.Id && r.DeleteFlag == false)
                        .ToListAsync();

                    if (rooms == null || rooms.Count == 0)
                    {
                        continue;
                    }

                    // コピー先の部屋情報を作成
                    foreach (MRoom room in rooms)
                    {
                        if (!await Copy.CopyRoom(_context, OperatorName, newfloor.Id, room.Id, room.RoomNumber, false))
                        {
                            throw new Exception("部屋情報の複製に失敗しました。");
                        }
                    }
                }
                await _context.SaveChangesAsync();

            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return false;
            }

            return true;
        }


        // PUT: api/MBuildings/
        [HttpPut("edit-building")]
        public async Task<ActionResult<bool>> EditBuilding(BuildingViewModel model)
        {
            MBuilding? target;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MBuildings
                    .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();

                if (target == null)
                {
                    return NotFound();
                }

                DateTime dateTime = DateTime.Now;
                target.BuildingNumber = model.BuildingNumber;
                target.BuildingName = model.BuildingName;
                target.UpdateDateTime = dateTime;
                target.UpdateUser = OperatorName;

                await _context.SaveChangesAsync();

                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/MBuildings/
        [HttpPut("delete-building")]
        public async Task<ActionResult<bool>> DeleteBuilding(int buildingId)
        {
            MBuilding? target = null;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MBuildings.FindAsync(buildingId);
                if (target == null)
                {
                    return NotFound();
                }

                target.DeleteFlag = true;
                target.UpdateUser = OperatorName;
                target.UpdateDateTime = DateTime.Now;
                target.UpdateUser = OperatorName;

                await _context.SaveChangesAsync();

                return Ok("success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }
    }
}
