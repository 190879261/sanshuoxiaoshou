﻿﻿﻿﻿﻿﻿﻿﻿﻿using System.Net.Http.Headers;
using ClosedXML.Excel;

namespace MyFurionApi.Application;

/// <summary>
/// 导出服务
/// </summary>
public class ExportService : IExportService, ITransient
{
    private readonly ILogger<ExportService> _logger;
    private readonly IConfiguration _config;

    public ExportService(ILogger<ExportService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    /// <summary>
    /// 导出到excel或pdf
    /// </summary>
    /// <param name="templateName">导出模板.xlsx</param>
    /// <param name="fileName">$"Demo-{DateTime.Now.ToFileTime()}"</param>
    /// <param name="format">excel或pdf</param>
    /// <param name="exportData">数据</param>
    /// <example>https://github.com/mini-software/MiniExcel/blob/master/README.zh-CN.md</example>
    /// <returns>返回文件的访问地址</returns>
    public async Task<string> Export(string templateName, string fileName, string format, object exportData)
    {
        #region 文件准备

        // 站点静态资源根目录 (wwwroot), 模板与导出文件都放在它下面
        var webRootPath = App.WebHostEnvironment.WebRootPath;
        // 导出模板的物理路径, 例如 wwwroot/template/采购列表.xlsx
        var templatePath = Path.Combine(webRootPath, "template", templateName);
        if (!File.Exists(templatePath)) throw Oops.Oh("模板文件不存在");
        // 导出文件相对目录 (对应浏览器访问地址), excel 与 pdf 分目录存放便于区分
        var saveFolder = Path.Combine("uploads", "export", "excel");
        var saveFolderPdf = Path.Combine("uploads", "export", "pdf");
        // 导出文件物理目录, 首次导出时可能不存在, 需要提前创建
        var saveFolderIO = Path.Combine(webRootPath, saveFolder);
        var saveFolderPdfIO = Path.Combine(webRootPath, saveFolderPdf);

        if (!Directory.Exists(saveFolderIO)) Directory.CreateDirectory(saveFolderIO);
        if (!Directory.Exists(saveFolderPdfIO)) Directory.CreateDirectory(saveFolderPdfIO);

        // 本次要生成的 excel: 相对路径用于返回给前端, 物理路径用于写文件
        var newFileRelative = Path.Combine("uploads", "export", "excel", $"{fileName}.xlsx");
        var newFileIOPath = Path.Combine(webRootPath, newFileRelative);
        // 同名文件已存在时先删除, 否则 MiniExcel 追加写入会残留旧数据
        if (File.Exists(newFileIOPath)) File.Delete(newFileIOPath);

        #endregion

        // 按模板填充数据生成 excel (MiniExcel 只支持 .xlsx 模板)
        await MiniExcelLibs.MiniExcel.SaveAsByTemplateAsync(newFileIOPath, templatePath, exportData);

        // 统一返回相对路径 (以 / 开头), 由前端/网关按当前访问域名去取, 避免硬编码域名
        if (format.Equals("excel"))
        {
            // 只要 excel, 直接返回 excel 的相对地址 (分隔符转成 URL 用的 /)
            return "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
        }
        else
        {
            // 需要 pdf: 先在 excel 目录生成中间文件, 再转成 pdf 输出到 pdf 目录
            var pdfRelative = Path.Combine("uploads", "export", "pdf", $"{fileName}.pdf");
            var pdfIOPath = Path.Combine(webRootPath, pdfRelative);

            // 转换成功返回 pdf 地址; 转换失败 (如 Gotenberg 不可用) 则降级返回 excel 地址
            if (await ExcelToPdf(newFileIOPath, pdfIOPath))
                return "/" + pdfRelative.Replace(Path.DirectorySeparatorChar, '/');
            else
                return "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
        }
    }

    /// <summary>
    /// 使用ClosedXML导出excel或PDF
    /// </summary>
    /// <param name="templateName">导出模板.xlsx</param>
    /// <param name="fileName">$"Demo-{DateTime.Now.ToFileTime()}"</param>
    /// <param name="format">excel或pdf</param>
    /// <param name="fillData">每行自定义操作</param>
    /// <example>https://github.com/ClosedXML/ClosedXML</example>
    /// <returns></returns>
    public async Task<string> Export(string templateName, string fileName, string format, Action<XLWorkbook> fillData)
    {
        #region 文件准备

        var webRootPath = App.WebHostEnvironment.WebRootPath;
        var templatePath = Path.Combine(webRootPath, "template", templateName);
        if (!File.Exists(templatePath)) throw Oops.Oh("模板文件不存在");
        var saveFolder = Path.Combine("uploads", "export", "excel");
        var saveFolderPdf = Path.Combine("uploads", "export", "pdf");
        var saveFolderIO = Path.Combine(webRootPath, saveFolder);
        var saveFolderPdfIO = Path.Combine(webRootPath, saveFolderPdf);

        if (!Directory.Exists(saveFolderIO)) Directory.CreateDirectory(saveFolderIO);
        if (!Directory.Exists(saveFolderPdfIO)) Directory.CreateDirectory(saveFolderPdfIO);

        var newFileRelative = Path.Combine("uploads", "export", "excel", $"{fileName}.xlsx");
        var newFileIOPath = Path.Combine(webRootPath, newFileRelative);
        if (File.Exists(newFileIOPath)) File.Delete(newFileIOPath);

        var projectTempPath = Path.Combine(webRootPath, "temp");
        if (!Directory.Exists(projectTempPath)) Directory.CreateDirectory(projectTempPath);

        #endregion

        var originalTemp = Environment.GetEnvironmentVariable("TEMP");
        var originalTmp = Environment.GetEnvironmentVariable("TMP");
        Environment.SetEnvironmentVariable("TEMP", projectTempPath);
        Environment.SetEnvironmentVariable("TMP", projectTempPath);

        try
        {
            using (var workbook = new XLWorkbook(templatePath))
            {
                fillData(workbook);
                workbook.SaveAs(newFileIOPath);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEMP", originalTemp);
            Environment.SetEnvironmentVariable("TMP", originalTmp);
        }


        if (format.Equals("excel"))
        {
            return "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
        }
        else
        {
            var pdfRelative = Path.Combine("uploads", "export", "pdf", $"{fileName}.pdf");
            var pdfIOPath = Path.Combine(webRootPath, pdfRelative);

            if (await ExcelToPdf(newFileIOPath, pdfIOPath))
                return "/" + pdfRelative.Replace(Path.DirectorySeparatorChar, '/');
            else
                return "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
        }
    }

    /// <summary>
    /// 设置单元格常用样式
    /// </summary>
    /// <param name="cell">单元格</param>
    /// <param name="horizontal">水平对齐</param>
    /// <param name="vertical">垂直对齐</param>
    /// <param name="fontSize">文字大小</param>
    /// <param name="fontColor">文字颜色</param>
    /// <param name="bold">是否加粗</param>
    /// <param name="wapText">是否自动换行</param>
    /// <param name="border">是否加边框</param>
    /// <param name="bgColor">背景色</param>
    public void SetCellStyle(IXLCell cell, XLAlignmentHorizontalValues horizontal = XLAlignmentHorizontalValues.Center, XLAlignmentVerticalValues vertical = XLAlignmentVerticalValues.Center, int fontSize = 11, string fontColor = "#000000", bool bold = false, bool wapText = false, bool border = true, string bgColor = null)
    {
        cell.Style.Alignment.Horizontal = horizontal;
        cell.Style.Alignment.Vertical = vertical;
        cell.Style.Alignment.WrapText = wapText;
        cell.Style.Font.FontSize = fontSize;
        cell.Style.Font.Bold = bold;
        cell.Style.Font.FontColor = XLColor.FromHtml(fontColor);
        if (border)
        {
            cell.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            cell.Style.Border.SetOutsideBorderColor(XLColor.Black);
        }
        if (bgColor.IsNotNull())
        {
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(bgColor);
        }
    }

    /// <summary>
    /// 设置单元格常用样式
    /// </summary>
    /// <param name="cell">单元格</param>
    /// <param name="horizontal">水平对齐</param>
    /// <param name="vertical">垂直对齐</param>
    /// <param name="fontSize">文字大小</param>
    /// <param name="fontColor">文字颜色</param>
    /// <param name="bold">是否加粗</param>
    /// <param name="wapText">是否自动换行</param>
    /// <param name="border">是否加边框</param>
    /// <param name="bgColor">背景色</param>
    public void SetCellStyle(IXLRange cell, XLAlignmentHorizontalValues horizontal = XLAlignmentHorizontalValues.Center, XLAlignmentVerticalValues vertical = XLAlignmentVerticalValues.Center, int fontSize = 11, string fontColor = "#000000", bool bold = false, bool wapText = false, bool border = true, string bgColor = null)
    {
        cell.Style.Alignment.Horizontal = horizontal;
        cell.Style.Alignment.Vertical = vertical;
        cell.Style.Alignment.WrapText = wapText;
        cell.Style.Font.FontSize = fontSize;
        cell.Style.Font.Bold = bold;
        cell.Style.Font.FontColor = XLColor.FromHtml(fontColor);
        if (border)
        {
            cell.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
            cell.Style.Border.SetOutsideBorderColor(XLColor.Black);
        }
        if (bgColor.IsNotNull())
        {
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(bgColor);
        }
    }

    /// <summary>
    /// 根据文本内容长度获取行高
    /// </summary>
    /// <param name="content">文本内容</param>
    /// <param name="baseHeight">基础行高（字符较短时用这个）</param>
    /// <param name="threshold">超过多少字符开始增高</param>
    /// <param name="extraPerChar">每多1个字符增加多少高度</param>
    /// <param name="maxHeight">最大行高限制，默认50</param>
    /// <returns></returns>
    public double GetRowHeightByLength(string content, double baseHeight = 28, int threshold = 20, double extraPerChar = 1.0, double maxHeight = 50)
    {
        if (string.IsNullOrEmpty(content)) return baseHeight;
        int len = content.Length;
        if (len <= threshold) return baseHeight;
        double height = baseHeight + (len - threshold) * extraPerChar;
        return height > maxHeight ? maxHeight : height;
    }

    /// <summary>
    /// 获取图片的绝对地址
    /// <param name="relativePath">相对路径，/uploads/a/b.jpg</param>
    /// </summary>
    public string GetAbsolutePath(string relativePath)
    {
        if (relativePath.IsNull()) return null;
        var filePath = relativePath.TrimStart('/', '\\');//不能以/开头
        var webRootPath = App.WebHostEnvironment.WebRootPath;
        var fileIOPath = Path.Combine(webRootPath, filePath);
        return System.IO.File.Exists(fileIOPath) ? fileIOPath : null;
    }

    /// <summary>
    /// Excel转PDF
    /// </summary>
    /// <param name="excelPath">excel文件的物理路径</param>
    /// <param name="pdfPath">输出pdf的物理路径</param>
    /// <returns></returns>
    public async Task<bool> ExcelToPdf(string excelPath, string pdfPath)
    {
        //Docker 安装服务
        //docker run --name gotenberg -p 5924:3000 --restart=always --network 1panel-network -d gotenberg/gotenberg:8

        try
        {
            if (!File.Exists(excelPath)) return false;
            if (File.Exists(pdfPath)) File.Delete(pdfPath);

            var host = _config["PDFService:Host"];
            if (string.IsNullOrWhiteSpace(host))
            {
                _logger.LogWarning("未配置 PDFService:Host，无法执行 Excel 转 PDF");
                return false;
            }

            var url = $"{host.TrimEnd('/')}/forms/libreoffice/convert";

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            using var content = new MultipartFormDataContent();
            var fileBytes = await File.ReadAllBytesAsync(excelPath);
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            content.Add(fileContent, "files", Path.GetFileName(excelPath));

            var response = await client.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("Excel转PDF失败，状态码：{StatusCode}，响应内容：{Error}", response.StatusCode, error);
                return false;
            }

            var pdfBytes = await response.Content.ReadAsByteArrayAsync();
            await File.WriteAllBytesAsync(pdfPath, pdfBytes);
            return File.Exists(pdfPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excel转PDF出现错误");
            return false;
        }
    }

}