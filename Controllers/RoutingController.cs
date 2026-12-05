using Microsoft.AspNetCore.Mvc;

// IGW とルートテーブルの接続・経路・サブネット関連付けを管理する。
public class RoutingController(CloudStore s):Controller
{
    [HttpGet] public IActionResult Index()=>View(s);
    IActionResult Done(string id,string action){s.Log(HttpContext.Session.GetString("user")!,id,action);return RedirectToAction(nameof(Index));}
    [HttpPost] public IActionResult Gateway(string name){
        if(string.IsNullOrWhiteSpace(name))return BadRequest("Name is required.");
        var g=new InternetGateway(s.Id("igw"),name);s.Gateways.Add(g);return Done(g.Id,"Create gateway");
    }
    [HttpPost] public IActionResult Attach(string gatewayId,string vpcId){
        if(!s.Gateways.Any(g=>g.Id==gatewayId)||!s.Vpcs.Any(v=>v.Id==vpcId))return NotFound();
        if(s.Attachments.Any(a=>a.GatewayId==gatewayId||a.VpcId==vpcId))return Conflict("Gateway or VPC already attached.");
        s.Attachments.Add(new(gatewayId,vpcId));return Done(gatewayId,"Attach");
    }
    [HttpPost] public IActionResult Detach(string gatewayId){
        var a=s.Attachments.Find(x=>x.GatewayId==gatewayId);if(a==null)return NotFound();
        if(s.Routes.Any(r=>r.GatewayId==gatewayId))return Conflict("Remove routes targeting this gateway first.");
        s.Remove(s.Attachments,a);return Done(gatewayId,"Detach");
    }
    [HttpPost] public IActionResult DeleteGateway(string gatewayId){
        var g=s.Gateways.Find(x=>x.Id==gatewayId);if(g==null)return NotFound();
        if(s.Attachments.Any(a=>a.GatewayId==gatewayId))return Conflict("Detach this gateway first.");
        s.Remove(s.Gateways,g);return Done(gatewayId,"Delete gateway");
    }
    [HttpPost] public IActionResult Table(string name,string vpcId){
        var v=s.Vpcs.Find(v=>v.Id==vpcId);if(v==null)return NotFound();if(string.IsNullOrWhiteSpace(name))return BadRequest("Name is required.");
        return Done(s.CreateTable(v,name).Id,"Create route table");
    }
    [HttpPost] public IActionResult AddRoute(string tableId,string destination,string gatewayId){
        var t=s.Tables.Find(x=>x.Id==tableId);if(t==null)return NotFound();
        if(!Ipv4Block.TryParseSource(destination,out var block))return BadRequest("Use an IPv4 network CIDR.");
        // フォームの gatewayId は IGW と NAT の両方を受ける。同じ VPC の宛先のみ許可する。
        bool nat=s.Nats.Any(n=>n.Id==gatewayId && n.VpcId==t.VpcId);
        if(!nat && !s.Attachments.Any(a=>a.GatewayId==gatewayId&&a.VpcId==t.VpcId))return BadRequest("Choose a gateway in this VPC.");
        if(s.Routes.Any(r=>r.TableId==tableId&&r.Destination==block.ToString()))return Conflict("Destination already exists.");
        s.Routes.Add(new(tableId,block.ToString(),t.VpcId,nat?null:gatewayId,nat?gatewayId:null));return Done(tableId,"Add route");
    }
    [HttpPost] public IActionResult DeleteRoute(string tableId,string destination){
        var r=s.Routes.Find(r=>r.TableId==tableId&&r.Destination==destination);if(r==null)return NotFound();
        if(r.GatewayId==null && r.NatId==null)return Conflict("The local route is permanent.");s.Remove(s.Routes,r);return Done(tableId,"Delete route");
    }
    [HttpPost] public IActionResult Associate(string tableId,string subnetId){
        var t=s.Tables.Find(x=>x.Id==tableId);var sub=s.Subnets.Find(x=>x.Id==subnetId);if(t==null||sub==null)return NotFound();
        if(t.VpcId!=sub.VpcId)return BadRequest("Subnet and table must belong to the same VPC.");
        var a=s.Associations.Find(x=>x.SubnetId==subnetId);if(a==null)s.Associations.Add(new(subnetId,tableId,t.VpcId));else a.TableId=tableId;
        return Done(subnetId,"Associate route table");
    }
    [HttpPost] public IActionResult Disassociate(string subnetId){var a=s.Associations.Find(x=>x.SubnetId==subnetId);if(a==null)return NotFound();s.Remove(s.Associations,a);return Done(subnetId,"Disassociate route table");}
}
