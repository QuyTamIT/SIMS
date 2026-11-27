using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SIMS.Application.Common;

namespace SIMS.Application.Transfers;

public sealed record TransferTable(IReadOnlyList<string> Headers,IReadOnlyList<IReadOnlyList<string>> Rows);
public sealed record TransferFilter(string? Search=null,Guid? DepartmentId=null,Guid? CourseId=null,Guid? SemesterId=null,bool OnlyBlankGrades=false);

public static partial class AcademicWorkbook
{
    public const string ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const int MaxBytes=2*1024*1024;
    private static readonly XNamespace Sheet="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace OfficeRel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRel="http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Content="http://schemas.openxmlformats.org/package/2006/content-types";
    public static byte[] Write(TransferTable table)
    {
        if(table.Headers.Count is <1 or >16||table.Rows.Count>5000||table.Rows.Any(r=>r.Count!=table.Headers.Count))throw new ManagementInputException("Bảng export vượt giới hạn hoặc không đúng cấu trúc.");
        using var output=new MemoryStream();
        using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
            Part(zip,"[Content_Types].xml",new XElement(Content+"Types",new XElement(Content+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),new XElement(Content+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),Override("/xl/workbook.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),Override("/xl/worksheets/sheet1.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),Override("/xl/styles.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
            Part(zip,"_rels/.rels",new XElement(PackageRel+"Relationships",Relationship("rId1","officeDocument","xl/workbook.xml")));
            Part(zip,"xl/workbook.xml",new XElement(Sheet+"workbook",new XAttribute(XNamespace.Xmlns+"r",OfficeRel),new XElement(Sheet+"sheets",new XElement(Sheet+"sheet",new XAttribute("name","Data"),new XAttribute("sheetId",1),new XAttribute(OfficeRel+"id","rId1")))));
            Part(zip,"xl/_rels/workbook.xml.rels",new XElement(PackageRel+"Relationships",Relationship("rId1","worksheet","worksheets/sheet1.xml"),Relationship("rId2","styles","styles.xml")));
            Part(zip,"xl/styles.xml",Styles());
            var rows=new XElement(Sheet+"sheetData");var all=new[]{table.Headers}.Concat(table.Rows);
            var rowNumber=0;foreach(var row in all){rowNumber++;var element=new XElement(Sheet+"row",new XAttribute("r",rowNumber));for(var col=0;col<row.Count;col++){var value=row[col]??"";if(value.Length>8192)throw new ManagementInputException("Dữ liệu chứa ký tự hoặc trường không hỗ trợ trong XLSX.");try{XmlConvert.VerifyXmlChars(value);}catch(XmlException){throw new ManagementInputException("Dữ liệu có ký tự không hợp lệ trong XML.");}element.Add(new XElement(Sheet+"c",new XAttribute("r",Column(col)+rowNumber),new XAttribute("t","inlineStr"),new XAttribute("s",rowNumber==1?1:0),new XElement(Sheet+"is",new XElement(Sheet+"t",new XAttribute(XNamespace.Xml+"space","preserve"),value))));}rows.Add(element);}
            Part(zip,"xl/worksheets/sheet1.xml",new XElement(Sheet+"worksheet",new XElement(Sheet+"sheetViews",new XElement(Sheet+"sheetView",new XAttribute("workbookViewId",0),new XElement(Sheet+"pane",new XAttribute("ySplit",1),new XAttribute("topLeftCell","A2"),new XAttribute("activePane","bottomLeft"),new XAttribute("state","frozen")))),new XElement(Sheet+"cols",table.Headers.Select((h,i)=>new XElement(Sheet+"col",new XAttribute("min",i+1),new XAttribute("max",i+1),new XAttribute("width",h.Contains("Id",StringComparison.Ordinal)?40:24),new XAttribute("customWidth",1)))),rows,new XElement(Sheet+"autoFilter",new XAttribute("ref","A1:"+Column(table.Headers.Count-1)+Math.Max(1,rowNumber)))));
        }
        return output.ToArray();
    }
    private static XElement Override(string path,string type)=>new(Content+"Override",new XAttribute("PartName",path),new XAttribute("ContentType",type));
    private static XElement Relationship(string id,string type,string target)=>new(PackageRel+"Relationship",new XAttribute("Id",id),new XAttribute("Type",OfficeRel.NamespaceName+"/"+type),new XAttribute("Target",target));
    private static string Column(int index)=>((char)('A'+index)).ToString();
    private static void Part(ZipArchive zip,string name,XElement root){using var stream=zip.CreateEntry(name,CompressionLevel.Optimal).Open();using var writer=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=false});new XDocument(new XDeclaration("1.0","UTF-8","yes"),root).Save(writer);}
    private static XElement Styles()=>new(Sheet+"styleSheet",
        new XElement(Sheet+"fonts",new XAttribute("count",2),new XElement(Sheet+"font",new XElement(Sheet+"sz",new XAttribute("val",11)),new XElement(Sheet+"name",new XAttribute("val","Calibri"))),new XElement(Sheet+"font",new XElement(Sheet+"b"),new XElement(Sheet+"color",new XAttribute("rgb","FFFFFFFF")),new XElement(Sheet+"sz",new XAttribute("val",11)),new XElement(Sheet+"name",new XAttribute("val","Calibri")))),
        new XElement(Sheet+"fills",new XAttribute("count",3),new XElement(Sheet+"fill",new XElement(Sheet+"patternFill",new XAttribute("patternType","none"))),new XElement(Sheet+"fill",new XElement(Sheet+"patternFill",new XAttribute("patternType","gray125"))),new XElement(Sheet+"fill",new XElement(Sheet+"patternFill",new XAttribute("patternType","solid"),new XElement(Sheet+"fgColor",new XAttribute("rgb","FF245BD4")),new XElement(Sheet+"bgColor",new XAttribute("indexed",64))))),
        new XElement(Sheet+"borders",new XAttribute("count",1),new XElement(Sheet+"border",new XElement(Sheet+"left"),new XElement(Sheet+"right"),new XElement(Sheet+"top"),new XElement(Sheet+"bottom"),new XElement(Sheet+"diagonal"))),
        new XElement(Sheet+"cellStyleXfs",new XAttribute("count",1),new XElement(Sheet+"xf",new XAttribute("numFmtId",0),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0))),
        new XElement(Sheet+"cellXfs",new XAttribute("count",2),new XElement(Sheet+"xf",new XAttribute("numFmtId",49),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0),new XAttribute("xfId",0),new XAttribute("applyNumberFormat",1)),new XElement(Sheet+"xf",new XAttribute("numFmtId",49),new XAttribute("fontId",1),new XAttribute("fillId",2),new XAttribute("borderId",0),new XAttribute("xfId",0),new XAttribute("applyFill",1))),
        new XElement(Sheet+"cellStyles",new XAttribute("count",1),new XElement(Sheet+"cellStyle",new XAttribute("name","Normal"),new XAttribute("xfId",0),new XAttribute("builtinId",0))));
}
