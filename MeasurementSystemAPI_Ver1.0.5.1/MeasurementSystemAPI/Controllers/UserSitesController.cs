using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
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

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserSitesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UserSitesController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public UserSitesController(ApplicationDbContext context, ILogger<UserSitesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET api/UserSites/user/5  => [1,2,3] (SiteId配列)
        [HttpGet("user/{userId:int}")]
        public async Task<ActionResult<IEnumerable<int>>> GetAssigned(int userId)
        {
            Log.LogCallRequest(this, _logger);

            var ids = await _context.Set<MAssignment>()
                .Where(a => a.UserId == userId && !a.DeleteFlag)
                .Select(a => a.SiteId)
                .ToListAsync();

            return Ok(ids);
        }

        // PUT api/UserSites/user/5  Body: [1,2,3]  => 全置換
        [HttpPut("user/{userId:int}")]
        public async Task<IActionResult> PutAssigned(int userId, [FromBody] List<int> siteIds)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                siteIds ??= new List<int>();
                var now = DateTime.Now;
                var next = siteIds.ToHashSet();

                // 対象ユーザーの全履歴（削除済み含む）を取得
                var all = await _context.Set<MAssignment>()
                    .Where(a => a.UserId == userId)
                    .ToListAsync();

                // いま有効なもの
                var active = all.Where(a => !a.DeleteFlag).ToList();
                var activeSet = active.Select(a => a.SiteId).ToHashSet();

                // 無効化（削除）対象
                var toDisable = active.Where(a => !next.Contains(a.SiteId)).ToList();
                foreach (var a in toDisable)
                {
                    a.DeleteFlag = true;
                    a.UpdateUser = OperatorName;
                    a.UpdateDateTime = now;
                }

                // 追加／再有効化
                foreach (var sid in next)
                {
                    var rec = all.FirstOrDefault(x => x.SiteId == sid);
                    if (rec == null)
                    {
                        // 新規追加
                        var add = new MAssignment
                        {
                            UserId = userId,
                            SiteId = sid,
                            DeleteFlag = false,
                            InsertUser = OperatorName,
                            InsertDateTime = now,
                            UpdateUser = OperatorName,
                            UpdateDateTime = now
                        };
                        _context.Set<MAssignment>().Add(add);
                    }
                    else if (rec.DeleteFlag)
                    {
                        // 再有効化
                        rec.DeleteFlag = false;
                        rec.UpdateUser = OperatorName;
                        rec.UpdateDateTime = now;
                    }
                    // 既に有効なら何もしない
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {

            }

            return NoContent();
        }
    }
}
