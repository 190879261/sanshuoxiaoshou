// ============================================================
// 远程数据导入器（JSON -> MySQL 导入脚本生成）
// 输入: D:\downloads\remote_data\*.json (从部署站只读接口抓取)
//       D:\downloads\remote_data\columns.tsv (information_schema 列清单)
// 输出: D:\downloads\remote_data\import.sql
// 生成内容: TRUNCATE 业务表 -> 按原始 Id INSERT -> 自增修复 -> 层级函数重算
// 注意: 本工具只操作本地库，不访问远端。
// ============================================================
using System.Text;
using System.Text.Json;

var destDir   = @"D:\downloads\remote_data";
var columnsTsv = Path.Combine(destDir, "columns.tsv");
var outSql    = Path.Combine(destDir, "import.sql");

// (表名, JSON 文件, 是否树形) ; contract/contractitem/tree 远端无数据, 仅清空
var jobs = new (string Table, string File, bool IsTree)[]
{
    ("customercategory",      "CustomerCategory.raw.json",      true),
    ("productcategory",       "ProductCategory.raw.json",       true),
    ("materialcategory",      "MaterialCategory.raw.json",      true),
    ("suppliercategory",      "SupplierCategory.raw.json",      true),
    ("sysdirectorycategory",  "SysDirectoryCategory.raw.json",  true),
    ("sysdirectoryitem",      "SysDirectoryItem.json",          false),
    ("customerinfo",          "CustomerInfo.json",              false),
    ("productinfo",           "ProductInfo.json",               false),
    ("materialinfo",          "MaterialInfo.json",              false),
    ("supplierinfo",          "SupplierInfo.json",              false),
    ("ordersale",             "OrderSale.json",                 false),
};
var clearOnly = new[] { "contract", "contractitem", "tree" };

// ---------- 列清单 ----------
var tableColumns = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
foreach (var line in File.ReadAllLines(columnsTsv, Encoding.UTF8))
{
    if (string.IsNullOrWhiteSpace(line)) continue;
    var parts = line.Split('\t');
    if (parts.Length < 2) continue;
    var t = parts[0].Trim(); var c = parts[1].Trim();
    if (!tableColumns.TryGetValue(t, out var list)) tableColumns[t] = list = new();
    list.Add(c);
}

var sb = new StringBuilder();
sb.AppendLine("-- 由 RemoteDataImporter 生成; 手工检查后用 mysql CLI 执行");
sb.AppendLine("SET NAMES utf8mb4;");
sb.AppendLine("USE sale;");
sb.AppendLine();

var opts = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

string Esc(string s) => s.Replace("\\", "\\\\").Replace("'", "\\'")
                         .Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");

string Literal(in JsonElement v)
{
    switch (v.ValueKind)
    {
        case JsonValueKind.Null or JsonValueKind.Undefined: return "NULL";
        case JsonValueKind.True:  return "1";
        case JsonValueKind.False: return "0";
        case JsonValueKind.Number: return v.GetRawText();          // 保留原始精度
        case JsonValueKind.String: return "'" + Esc(v.GetString()!) + "'";
        default: return "'" + Esc(v.GetRawText()) + "'";           // Object/Array -> JSON 字符串
    }
}

var totalRows = 0;
foreach (var (table, file, isTree) in jobs)
{
    if (!tableColumns.TryGetValue(table, out var cols))
    {
        Console.WriteLine($"[跳过] {table}: 列清单缺失");
        continue;
    }
    var path = Path.Combine(destDir, file);
    if (!File.Exists(path))
    {
        Console.WriteLine($"[跳过] {table}: 文件缺失 {file}");
        sb.AppendLine($"-- 跳过 {table}: 无数据文件 {file}");
        continue;
    }

    using var doc = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8), opts);
    JsonElement root = doc.RootElement;
    if (root.ValueKind == JsonValueKind.Object)
    {
        if (root.TryGetProperty("Data", out var d)) root = d;      // 树形接口包了一层
        else if (root.TryGetProperty("StatusCode", out _)) root = default; // 空数据
    }

    var rows = new List<JsonElement>();
    if (root.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in root.EnumerateArray())
        {
            if (isTree) Flatten(item, rows);
            else rows.Add(item);
        }
    }
    else if (root.ValueKind == JsonValueKind.Object && !isTree)
    {
        if (root.TryGetProperty("Items", out var items))
            foreach (var item in items.EnumerateArray()) rows.Add(item);
    }

    sb.AppendLine($"-- ============ {table} ({rows.Count} 行) ============");
    sb.AppendLine($"TRUNCATE TABLE `{table}`;");
    var maxId = 0;
    foreach (var row in rows)
    {
        if (row.ValueKind != JsonValueKind.Object) continue;
        var colsPart = new List<string>();
        var valsPart = new List<string>();
        foreach (var p in row.EnumerateObject())
        {
            var col = cols.FirstOrDefault(c => string.Equals(c, p.Name, StringComparison.OrdinalIgnoreCase));
            if (col == null) continue;                              // 视图冗余字段(CategoryName等)自动跳过
            colsPart.Add("`" + col + "`");
            valsPart.Add(Literal(p.Value));
        }
        if (colsPart.Count == 0) continue;
        if (cols.Any(c => c.Equals("IsDeleted", StringComparison.OrdinalIgnoreCase)) &&
            !colsPart.Any(c => c.Equals("`IsDeleted`", StringComparison.OrdinalIgnoreCase)))
        {
            colsPart.Add("`IsDeleted`");
            valsPart.Add("0");
        }
        sb.AppendLine($"INSERT INTO `{table}` ({string.Join(", ", colsPart)}) VALUES ({string.Join(", ", valsPart)});");
        if (row.TryGetProperty("Id", out var idEl) && idEl.TryGetInt32(out var idv) && idv > maxId) maxId = idv;
    }
    if (maxId > 0) sb.AppendLine($"ALTER TABLE `{table}` AUTO_INCREMENT = {maxId + 1};");
    sb.AppendLine();
    totalRows += rows.Count;
    Console.WriteLine($"[OK] {table,-22} {rows.Count,4} 行 (最大Id {maxId})");
}

foreach (var t in clearOnly)
{
    sb.AppendLine($"TRUNCATE TABLE `{t}`;");
    Console.WriteLine($"[清空] {t} (远端无数据)");
}

// 层级重算(本地函数)
sb.AppendLine();
sb.AppendLine("SELECT fn_update_customer_category_layer(), fn_update_product_category_layer(), fn_update_material_category_layer(), fn_update_supplier_category_layer(), fn_update_directory_category_layer();");
sb.AppendLine("SELECT 'IMPORT_DONE';");

File.WriteAllText(outSql, sb.ToString(), new UTF8Encoding(false));
Console.WriteLine($"\n共 {totalRows} 行 -> {outSql}");

// 树形展开: 跳过 Parent/Childs, 递归收集
static void Flatten(JsonElement node, List<JsonElement> rows)
{
    if (node.ValueKind != JsonValueKind.Object) return;
    var clean = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
    foreach (var p in node.EnumerateObject())
    {
        if (p.Name.Equals("Parent", StringComparison.OrdinalIgnoreCase)) continue;
        if (p.Name.Equals("Childs", StringComparison.OrdinalIgnoreCase)) continue;
        clean[p.Name] = p.Value;
    }
    var buf = new MemoryStream();
    using (var w = new Utf8JsonWriter(buf))
    {
        w.WriteStartObject();
        foreach (var kv in clean)
        {
            w.WritePropertyName(kv.Key);
            kv.Value.WriteTo(w);
        }
        w.WriteEndObject();
    }
    rows.Add(JsonDocument.Parse(buf.ToArray()).RootElement.Clone());
    if (node.TryGetProperty("Childs", out var childs) && childs.ValueKind == JsonValueKind.Array)
        foreach (var c in childs.EnumerateArray()) Flatten(c, rows);
}
