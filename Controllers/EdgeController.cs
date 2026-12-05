using Microsoft.AspNetCore.Mvc;

// Elastic IP、NAT、サブネット ACL の構成を管理する。
public class EdgeController(CloudStore s):Controller
{
    [HttpGet] public IActionResult Index()=>View(s);
    IActionResult Done(string id,string action){s.Log(HttpContext.Session.GetString("user")!,id,action);return RedirectToAction(nameof(Index));}
    [HttpPost] public IActionResult Allocate(){
        var ip=Enumerable.Range(1,254).Select(n=>$"198.51.100.{n}").FirstOrDefault(ip=>s.Addresses.All(a=>a.Ip!=ip));if(ip==null)return Conflict("Address pool exhausted.");
        var a=new ElasticAddress(s.Id("eipalloc"),ip);s.Addresses.Add(a);return Done(a.Id,"Allocate EIP");
    }
    [HttpPost] public IActionResult Associate(string id,string instanceId){
        var a=s.Addresses.Find(x=>x.Id==id);var i=s.Instances.Find(x=>x.Id==instanceId);if(a==null||i==null)return NotFound();
        if(a.InstanceId!=null||s.Nats.Any(n=>n.AllocationId==id)||s.Addresses.Any(x=>x.InstanceId==instanceId))return Conflict("Address or instance already associated.");
        a.InstanceId=i.Id;i.PublicIp=a.Ip;return Done(id,"Associate EIP");
    }
    [HttpPost] public IActionResult Disassociate(string id){
        var a=s.Addresses.Find(x=>x.Id==id);if(a==null)return NotFound();if(a.InstanceId==null)return Conflict("Not associated with an instance.");
        var i=s.Instances.Find(x=>x.Id==a.InstanceId);if(i!=null)i.PublicIp="—";a.InstanceId=null;return Done(id,"Disassociate EIP");
    }
    [HttpPost] public IActionResult Release(string id){var a=s.Addresses.Find(x=>x.Id==id);if(a==null)return NotFound();if(a.InstanceId!=null||s.Nats.Any(n=>n.AllocationId==id))return Conflict("Address in use.");s.Remove(s.Addresses,a);return Done(id,"Release EIP");}
    [HttpPost] public IActionResult Nat(string name,string subnetId,string allocationId){
        var sub=s.Subnets.Find(x=>x.Id==subnetId);var a=s.Addresses.Find(x=>x.Id==allocationId);if(sub==null||a==null)return NotFound();
        if(string.IsNullOrWhiteSpace(name)||!s.Resolve(subnetId,sub.VpcId).IsPublic)return BadRequest("Choose a name and a subnet with an IGW default route.");
        if(a.InstanceId!=null||s.Nats.Any(n=>n.AllocationId==a.Id))return Conflict("Address in use.");
        var nat=new NatGateway(s.Id("nat"),name,sub.Id,sub.VpcId,a.Id);s.Nats.Add(nat);return Done(nat.Id,"Create NAT");
    }
    // 使用中の NAT は経路を先に削除し、宛先のないルートを残さない。
    [HttpPost] public IActionResult DeleteNat(string id){var n=s.Nats.Find(x=>x.Id==id);if(n==null)return NotFound();if(s.Routes.Any(r=>r.NatId==id))return Conflict("Remove NAT routes first.");s.Remove(s.Nats,n);return Done(id,"Delete NAT");}
    [HttpPost] public IActionResult Rule(string subnetId,string direction,int number,string protocol,int port,string cidr,string action){
        if(!s.Subnets.Any(x=>x.Id==subnetId)||direction is not ("Inbound" or "Outbound")||number is <1 or >32766||protocol is not ("ALL" or "TCP")||(protocol=="TCP"&&port is (<1 or >65535))||action is not ("ALLOW" or "DENY")||!Ipv4Block.TryParseSource(cidr,out var range))return BadRequest("Invalid ACL rule.");
        if(s.Acls.Any(r=>r.SubnetId==subnetId&&r.Direction==direction&&r.Number==number))return Conflict("Rule number already exists in this direction.");
        s.Acls.Add(new(subnetId,direction,number,protocol,protocol=="ALL"?0:port,range.ToString(),action=="ALLOW"));return Done(subnetId,"Add ACL rule");
    }
    [HttpPost] public IActionResult DeleteRule(string subnetId,string direction,int number){var r=s.Acls.Find(x=>x.SubnetId==subnetId&&x.Direction==direction&&x.Number==number);if(r==null)return NotFound();s.Remove(s.Acls,r);return Done(subnetId,"Delete ACL rule");}
}
