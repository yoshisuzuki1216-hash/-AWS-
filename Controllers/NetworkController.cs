using Microsoft.AspNetCore.Mvc;
// VPC・サブネット・セキュリティグループと受信ルールを管理する。
public class NetworkController(CloudStore s):Controller
{
    [HttpGet] public IActionResult Index(string id="vpcs")
    {
        if(id is not ("vpcs" or "subnets" or "sgs")) return NotFound();
        ViewBag.Kind=id; return View(s);
    }
    [HttpPost] public IActionResult Create(string kind,string name,string? cidr,string? vpcId,string? type)
    {
        if(string.IsNullOrWhiteSpace(name)) return BadRequest("Name is required.");
        var vpc=s.Vpcs.Find(v=>v.Id==vpcId);
        string id;
        switch(kind){
            case "vpcs" when Ipv4Block.TryParse(cidr,out _):
                id=s.Id("vpc"); var created=new Vpc(id,name,cidr!.Trim());s.Vpcs.Add(created);s.CreateTable(created,"main");break;
            // サブネットは VPC 内に収まり、同じ VPC の既存範囲と重複できない。
            case "subnets" when vpc!=null && Ipv4Block.TryParse(vpc.Cidr,out var parent) && Ipv4Block.TryParse(cidr,out var child) && child.First>=parent.First && child.Last<=parent.Last:
                if(s.Subnets.Any(x=>x.VpcId==vpcId && Ipv4Block.TryParse(x.Cidr,out var b) && b.First<=child.Last && b.Last>=child.First)) return BadRequest("Subnet overlaps an existing subnet.");
                id=s.Id("subnet"); s.Subnets.Add(new(id,name,vpc.Id,cidr!.Trim(),"Private")); break;
            case "sgs" when vpc!=null:
                id=s.Id("sg"); s.SecurityGroups.Add(new(id,name,vpc.Id)); break;
            default: return BadRequest("Check the VPC, subnet type and IPv4 network CIDR (/16 to /28).");
        }
        s.Log(HttpContext.Session.GetString("user")!,id,"Create");
        return RedirectToAction("Index",new{id=kind});
    }
    [HttpGet] public IActionResult Rules(string id) => s.SecurityGroups.Find(x=>x.Id==id) is {} sg ? View(sg) : NotFound();
    [HttpPost] public IActionResult AddRule(string id,string type,int? port,string source)
    {
        var sg=s.SecurityGroups.Find(x=>x.Id==id); if(sg==null)return NotFound();
        var tcp=type switch { "SSH"=>22,"HTTP"=>80,"HTTPS"=>443,"Custom TCP"=>port,_=>null };
        if(tcp is null or <1 or >65535 || !Ipv4Block.TryParseSource(source,out var block))return BadRequest("Specify a valid TCP port and IPv4 network CIDR (/0 to /32).");
        if(sg.Rules.Any(r=>r.Port==tcp && r.Source==block))return Conflict("This TCP port and source already exist.");
        sg.Rules.Add(new(s.Id("rule"),type,tcp.Value,block));
        s.Log(HttpContext.Session.GetString("user")!,id,"Add inbound rule");return RedirectToAction(nameof(Rules),new{id});
    }
    [HttpPost] public IActionResult DeleteRule(string id,string ruleId)
    {
        var sg=s.SecurityGroups.Find(x=>x.Id==id); if(sg==null || sg.Rules.RemoveAll(r=>r.Id==ruleId)==0)return NotFound();
        s.Log(HttpContext.Session.GetString("user")!,id,"Delete inbound rule");return RedirectToAction(nameof(Rules),new{id});
    }
}
