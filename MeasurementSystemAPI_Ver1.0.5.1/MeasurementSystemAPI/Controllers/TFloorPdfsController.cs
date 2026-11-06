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
using System.Configuration;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MFloorPdfsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MFloorPdfsController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _configuration;

        private readonly string pdfDirectory;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MFloorPdfsController(ApplicationDbContext context, ILogger<MFloorPdfsController> logger, IWebHostEnvironment env, IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _env = env;
            _configuration = configuration;
            pdfDirectory = _configuration["PdfSettings:Directory"] ?? "D:\\MeasurementSytemPdfs";
        }

        // GET: api/MFloorPdfs/
        [HttpGet("floor-pdfs")]
        public async Task<ActionResult<List<FloorPdfViewModel?>>> GetFloorPdfs(int floorId)
        {
            Log.LogCallRequest(this, _logger);

            var floorPdfs = await _context.TFloorPdfs
            .Where(f => f.Id == floorId && f.DeleteFlag == false)
            .OrderBy(f => f.Id)
            .Select(x => new FloorPdfViewModel {
                Id = x.Id,
                FloorId = x.FloorId,
                FileName = x.Filename,
                UploadedAt = x.InsertDateTime
            })
            .ToListAsync();

            if (floorPdfs == null)
            {
                return NotFound();
            }

            return Ok(floorPdfs);
        }

        /// <summary>
        /// 階層PDFアップロード
        /// POST api/floors/upload-pdf
        /// フォーム: file(IFormFile), floorId(int)
        /// </summary>
        [HttpPost("upload-pdf")]
        [ConfigurableRequestSizeLimit("PdfSettings:PdfMaxMB")]
        public async Task<IActionResult> UploadPdf([FromForm] IFormFile file, [FromForm] int floorId, [FromForm] string originalFileName)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("ファイルが選択されていません。");
            }

            if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("PDFファイルのみアップロードできます。");
            }

            // 対象の階層を取得
            var floor = await _context.MFloors.FirstOrDefaultAsync(f => f.Id == floorId);
            if (floor == null)
            {
                return NotFound($"FloorId={floorId} のデータが見つかりません。");
            }

            // 保存フォルダ (/floor-pdfs)
            var pdfFolder = Path.Combine(pdfDirectory, "floor-pdfs");
            if (!Directory.Exists(pdfFolder))
            {
                Directory.CreateDirectory(pdfFolder);
            }

            // ファイル名生成（上書きを避けるために時刻付き）
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var safeFileName = $"floor_{floorId}_{timestamp}.pdf";
            var filePath = Path.Combine(pdfFolder, safeFileName);

            // 保存
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // DB 更新
            var now = DateTime.Now;
            TFloorPdf newPdf = new TFloorPdf
            {
                Filename = safeFileName,
                FloorId = floorId,
                DeleteFlag = false,
                InsertUser = OperatorName,
                InsertDateTime = now,
                UpdateUser = OperatorName,
                UpdateDateTime = now,
                OriginalFilename = originalFileName ?? "",
            };

            _context.Add<TFloorPdf>(newPdf);

            await _context.SaveChangesAsync();

            return Ok("success");
        }

        /// <summary>
        /// 階層PDFのURLを返す
        /// </summary>
        /// <param name="floorId"></param>
        /// <returns></returns>
        [HttpGet("pdf-url")]
        public async Task<ActionResult<string>> GetPdfUrl(int floorId)
        {
            var floorPdf = await _context.TFloorPdfs.FirstOrDefaultAsync(f => f.FloorId == floorId && f.DeleteFlag == false);
            if (floorPdf == null)
            {
                return NotFound($"FloorId={floorId} のデータが見つかりません。");
            }

            if (string.IsNullOrEmpty(floorPdf.Filename))
            {
                return NotFound("この階層にはPDFが登録されていません。");
            }

            var pdfUrl = _configuration["PdfSettings:URL"]!;
            pdfUrl += $"/{floorPdf.Filename}";

            return Ok(pdfUrl);
        }

        /// <summary>
        /// 階層PDFを返す
        /// GET api/floors/{floorId}/pdf
        /// </summary>
        [HttpGet("{floorId}/pdf")]
        public async Task<IActionResult> GetPdf(int floorId)
        {
            var floorPdf = await _context.TFloorPdfs.FirstOrDefaultAsync(f => f.FloorId == floorId && f.DeleteFlag == false);
            if (floorPdf == null)
            {
                return NotFound($"FloorId={floorId} のデータが見つかりません。");
            }

            if (string.IsNullOrEmpty(floorPdf.Filename))
            {
                return NotFound("この階層にはPDFが登録されていません。");
            }

            var pdfFolder = Path.Combine(pdfDirectory, "floor-pdfs");
            var filePath = Path.Combine(pdfFolder, floorPdf.Filename);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("PDFファイルが見つかりませんでした。");
            }

            // ブラウザで開かせる
            var contentType = "application/pdf";
            return PhysicalFile(filePath, contentType, floorPdf.Filename);
        }

        // PUT: api/MFloors/
        [HttpPut("delete-floor-pdf")]
        public async Task<ActionResult<bool>> DeleteFloorPdf(int floorPdfId)
        {
            Log.LogCallRequest(this, _logger);

            var floorPdf = await _context.TFloorPdfs.FindAsync(floorPdfId);
            if (floorPdf == null)
            {
                return NotFound();
            }

            floorPdf.DeleteFlag = true;
            floorPdf.UpdateUser = OperatorName;
            floorPdf.UpdateDateTime = DateTime.Now;

            await _context.SaveChangesAsync();

            return true;
        }
    }
}
