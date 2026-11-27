using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using SIMS.Application.Common;

namespace SIMS.Application.Transfers;

public sealed record WorkbookImport(byte[] Csv,IReadOnlyList<int> SourceRows,IReadOnlyDictionary<int,string> Errors);
public static partial class AcademicWorkbook
{
    public static WorkbookImport Read(byte[] bytes,string kind)
    {
        try{return ReadPackage(bytes,kind);}catch(ManagementInputException){throw;}catch(Exception error)when(error is InvalidDataException or XmlException or FormatException or OverflowException or ArgumentException or InvalidOperationException or NotSupportedException){throw new ManagementInputException("XLSX không hợp lệ hoặc không hỗ trợ. Dùng file mẫu, một worksheet dữ liệu, không macro, công thức hay liên kết ngoài.");}
    }
    private static WorkbookImport ReadPackage(byte[] bytes,string kind)
    {
        var headers=AcademicCsv.Headers(kind);if(bytes.Length is 0 or >MaxBytes)throw new ManagementInputException("XLSX tối đa 2 MiB.");
        using var stream=new MemoryStream(bytes,false);using var zip=new ZipArchive(stream,ZipArchiveMode.Read);
        if(zip.Entries.Count is <4 or >64)throw new InvalidDataException();
        var entries=new Dictionary<string,ZipArchiveEntry>(StringComparer.Ordinal);long inflated=0;
        foreach(var entry in zip.Entries){
            var name=entry.FullName;inflated=checked(inflated+entry.Length);
            if(inflated>8*1024*1024||entry.Length>4*1024*1024||name.Length>180||name.Contains('\\')||name.StartsWith('/')||name.Contains(':')||name.Split('/').Any(p=>p is "." or "..")||!entries.TryAdd(name,entry))throw new InvalidDataException();
            if(name.Contains("vbaProject",StringComparison.OrdinalIgnoreCase)||name.Contains("activeX",StringComparison.OrdinalIgnoreCase)||name.Contains("externalLinks",StringComparison.OrdinalIgnoreCase)||name.Contains("embeddings",StringComparison.OrdinalIgnoreCase))throw new ManagementInputException("Không nhận workbook có macro, đối tượng nhúng hoặc liên kết ngoài.");
        }
        long consumed=0;var cache=new Dictionary<string,XDocument>(StringComparer.Ordinal);
        XDocument Part(string name){
            if(cache.TryGetValue(name,out var cached))return cached;if(!entries.TryGetValue(name,out var entry))throw new InvalidDataException();
            using var input=entry.Open();using var data=new MemoryStream();var buffer=new byte[8192];int read;
            while((read=input.Read(buffer))>0){consumed+=read;if(data.Length+read>4*1024*1024||consumed>8*1024*1024)throw new InvalidDataException();data.Write(buffer,0,read);}
            var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4*1024*1024,MaxCharactersFromEntities=0};data.Position=0;
            using(var scanner=XmlReader.Create(data,settings)){while(scanner.Read())if(scanner.Depth>32)throw new InvalidDataException();}
            data.Position=0;using var reader=XmlReader.Create(data,settings);var document=XDocument.Load(reader);cache.Add(name,document);return document;
        }
        foreach(var name in entries.Keys.Where(p=>p.EndsWith(".rels",StringComparison.OrdinalIgnoreCase)))
            if(Part(name).Descendants(PackageRel+"Relationship").Any(r=>string.Equals((string?)r.Attribute("TargetMode"),"External",StringComparison.OrdinalIgnoreCase)))throw new ManagementInputException("Workbook chứa liên kết ngoài; hãy gỡ liên kết trước khi import.");
        if(Part("[Content_Types].xml").Descendants().Attributes("ContentType").Any(a=>a.Value.Contains("macroEnabled",StringComparison.OrdinalIgnoreCase)||a.Value.Contains("vbaProject",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException();
        var workbook=Part("xl/workbook.xml");var sheets=workbook.Root?.Element(Sheet+"sheets")?.Elements(Sheet+"sheet").ToArray();
        if(sheets==null||sheets.Length!=1||((string?)sheets[0].Attribute("state")) is "hidden" or "veryHidden")throw new ManagementInputException("Import cần đúng một worksheet dữ liệu đang hiển thị.");
        var relationships=Part("xl/_rels/workbook.xml.rels").Root?.Elements(PackageRel+"Relationship").ToArray()??[];
        string Resolve(XElement relation){
            var target=(string?)relation.Attribute("Target")??throw new InvalidDataException();if(target.Contains('\\')||target.Contains(':')||target.Contains('#')||target.Contains('?'))throw new InvalidDataException();
            var parts=new List<string>();foreach(var part in (target.StartsWith('/')?target.TrimStart('/'):("xl/"+target)).Split('/')){if(part=="..") {if(parts.Count==0)throw new InvalidDataException();parts.RemoveAt(parts.Count-1);}else if(part!="."&&part!="")parts.Add(part);}return string.Join('/',parts);
        }
        var relation=relationships.SingleOrDefault(r=>(string?)r.Attribute("Id")== (string?)sheets[0].Attribute(OfficeRel+"id"));
        if(relation==null||(string?)relation.Attribute("Type")!=OfficeRel.NamespaceName+"/worksheet")throw new InvalidDataException();
        var sheetPath=Resolve(relation);if(!sheetPath.StartsWith("xl/worksheets/",StringComparison.Ordinal))throw new InvalidDataException();var sheet=Part(sheetPath);
        if(sheet.Root?.Name!=Sheet+"worksheet"||sheet.Descendants(Sheet+"f").Any())throw new ManagementInputException("Không import công thức. Chuyển các ô thành giá trị trước khi tải lại.");
        var stringsPart=relationships.SingleOrDefault(r=>(string?)r.Attribute("Type")==OfficeRel.NamespaceName+"/sharedStrings");
        var shared=stringsPart==null?[]:Part(Resolve(stringsPart)).Root?.Elements(Sheet+"si").Select(si=>string.Concat(si.Descendants(Sheet+"t").Select(t=>t.Value))).ToArray()??[];
        if(shared.Length>20000||shared.Any(s=>s.Length>8192))throw new InvalidDataException();
        var stylesPart=relationships.SingleOrDefault(r=>(string?)r.Attribute("Type")==OfficeRel.NamespaceName+"/styles");var styles=stylesPart==null?null:Part(Resolve(stylesPart));
        var formats=styles?.Root?.Element(Sheet+"numFmts")?.Elements(Sheet+"numFmt").ToDictionary(e=>(int)e.Attribute("numFmtId")!,e=>(string?)e.Attribute("formatCode")??"")??[];
        var dateStyles=styles?.Root?.Element(Sheet+"cellXfs")?.Elements(Sheet+"xf").Select(e=>{
            var id=(int?)e.Attribute("numFmtId")??0;if(id is >=14 and <=17)return true;
            if(!formats.TryGetValue(id,out var code))return false;code=Regex.Replace(code,@"""[^""]*""|\\.|\[[^\]]*\]","");return Regex.IsMatch(code,"[yY]")&&Regex.IsMatch(code,"[dD]")&&!Regex.IsMatch(code,"[hHsS]");
        }).ToArray()??[];
        var date1904=((string?)workbook.Root?.Element(Sheet+"workbookPr")?.Attribute("date1904")) is "1" or "true";
        var grid=new List<IReadOnlyList<string>>();var sourceRows=new List<int>();var errors=new Dictionary<int,string>();var last=0;
        foreach(var row in sheet.Root!.Element(Sheet+"sheetData")?.Elements(Sheet+"row")??[]){
            var number=(int?)row.Attribute("r")??last+1;if(last==0&&number!=1)throw new ManagementInputException("Header phải nằm ở hàng 1.");if(number<=last||number>AcademicCsv.MaxRows+1)throw new ManagementInputException("Worksheet tối đa 500 dòng dữ liệu sau header, không dùng vùng dữ liệu ở hàng lớn hơn 501.");last=number;
            var values=Enumerable.Repeat("",headers.Length).ToArray();var seen=new HashSet<int>();
            foreach(var cell in row.Elements(Sheet+"c")){
                var reference=(string?)cell.Attribute("r")??"";var match=Regex.Match(reference,@"\A([A-Z]{1,3})([1-9][0-9]*)\z");if(!match.Success||int.Parse(match.Groups[2].Value,CultureInfo.InvariantCulture)!=number)throw new InvalidDataException();
                var column=0;foreach(var ch in match.Groups[1].Value)column=checked(column*26+ch-'A'+1);column--;
                var type=(string?)cell.Attribute("t");var value=type=="inlineStr"?string.Concat(cell.Element(Sheet+"is")?.Descendants(Sheet+"t").Select(t=>t.Value)??[]):cell.Element(Sheet+"v")?.Value??"";
                if(type=="s"){if(!int.TryParse(value,out var index)||index<0||index>=shared.Length)throw new InvalidDataException();value=shared[index];}
                if(value.Length>8192)throw new InvalidDataException();if(column>=headers.Length){if(value.Length>0)throw new ManagementInputException("Có dữ liệu ngoài các cột của file mẫu.");continue;}if(!seen.Add(column))throw new InvalidDataException();
                if(number>1&&value.Length>0){
                    if(type is "e" or "b")errors[number]="Có ô lỗi/boolean không được hỗ trợ.";
                    if(headers[column]=="Code" && (type is null or "n"))errors[number]="Mã hồ sơ cần lưu dưới dạng Text để bảo toàn số 0 đầu mã.";
                    if((headers[column] is "DateOfBirth" or "EnrollmentDate" or "HireDate") && (type is null or "n")){
                        var style=(int?)cell.Attribute("s")??0;
                        if(style<0||style>=dateStyles.Length||!dateStyles[style]||!double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var serial)||!double.IsFinite(serial)||serial!=Math.Truncate(serial)||serial<0||serial>2958465||(!date1904&&(serial<1||serial==60)))errors[number]="Ngày Excel cần là ngày hợp lệ (không kèm giờ), hoặc nhập Text yyyy-MM-dd.";
                        else{try{value=(date1904?new DateTime(1904,1,1).AddDays(serial):DateTime.FromOADate(serial<60?serial+1:serial)).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}catch(ArgumentException){errors[number]="Giá trị ngày ngoài phạm vi hỗ trợ.";}}
                    }
                }
                values[column]=value;
            }
            if(number==1){if(!values.SequenceEqual(headers))throw new ManagementInputException("Header XLSX phải đúng tên và thứ tự file mẫu.");}
            else if(values.Any(v=>v.Length>0)){sourceRows.Add(number);grid.Add(values);}
        }
        if(last==0||sourceRows.Count==0)throw new ManagementInputException("Workbook chưa có dữ liệu sau header.");
        var csv=AcademicCsv.ForImport(new TransferTable(headers,grid));return new(csv,sourceRows,errors);
    }
}
