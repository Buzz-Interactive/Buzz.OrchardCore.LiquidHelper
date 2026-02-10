using System.Collections.Generic;

namespace Buzz.OrchardCore.LiquidHelper.Models;

public class ContentTypeStructure
{
    public string ContentType { get; set; }
    public List<ContentTypePartStructure> Parts { get; set; } = [];
}

public class ContentTypePartStructure
{
    public string PartName { get; set; }
    public string PartType { get; set; }
    public string[] Properties { get; set; }
    public List<ContentTypeFieldStructure> Fields { get; set; } = [];
}

public class ContentTypeFieldStructure
{
    public string FieldName { get; set; }
    public string FieldType { get; set; }
    public string[] Properties { get; set; }
}
