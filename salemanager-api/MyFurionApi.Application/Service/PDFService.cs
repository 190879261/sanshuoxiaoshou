using System.Net.Http.Headers;

namespace MyFurionApi.Application;

/// <summary>
/// PDF服务
/// </summary>
public class PDFService : IPDFService, ITransient
{
    private readonly ILogger<PDFService> _logger;
    private readonly IConfiguration _config;

    public PDFService(ILogger<PDFService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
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