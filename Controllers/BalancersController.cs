using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// ALB の構成、ヘルスチェック、模擬リクエストと履歴を扱う。
public record BalancerPage(CloudStore Store,List<LoadBalancer> Balancers,List<TargetGroup> Groups,List<AlbSubnet> Subnets,List<AlbGroup> Security,List<HttpListener> Listeners,List<TargetRegistration> Targets,List<AlbRequestLog> Logs);
public class BalancersController(CloudStore s,LabDbContext db):Controller
{
    BalancerPage PageData()=>new(s,db.Set<LoadBalancer>().ToList(),db.Set<TargetGroup>().ToList(),db.Set<AlbSubnet>().ToList(),db.Set<AlbGroup>().ToList(),db.Set<HttpListener>().ToList(),db.Set<TargetRegistration>().ToList(),db.Set<AlbRequestLog>().OrderByDescending(l=>l.Id).Take(100).ToList());
    [HttpGet] public IActionResult Index()=>View(PageData());
    [HttpGet] public IActionResult Health(string id){
        var p=PageData();var g=p.Groups.Find(x=>x.Id==id);if(g==null)return NotFound();
        // 同じ VPC でも無関係なサブネットは使わず、このグループへ転送する ALB の公開サブネットから疎通を判定する。
        var sources=s.Subnets.Where(sub=>s.Resolve(sub.Id,g.VpcId).IsPublic&&p.Subnets.Any(a=>a.SubnetId==sub.Id&&p.Listeners.Any(l=>l.AlbId==a.AlbId&&l.GroupId==id)));
        return Json(s.Instances.Where(i=>p.Targets.Any(t=>t.GroupId==id&&t.InstanceId==i.Id)).Select(i=>AlbTraffic.Check(s,i,g,sources)));
    }
    IActionResult Done(string id,string action){s.Log(HttpContext.Session.GetString("user")!,id,action);return RedirectToAction(nameof(Index));}
    [HttpPost] public IActionResult Create(string name,string vpcId,string[] subnetIds,string[] groupIds){
        var subs=subnetIds.Distinct().ToArray();var groups=groupIds.Distinct().ToArray();
        if(string.IsNullOrWhiteSpace(name)||subs.Length==0||groups.Length==0||subs.Any(id=>!s.Subnets.Any(x=>x.Id==id&&x.VpcId==vpcId))||groups.Any(id=>!s.SecurityGroups.Any(x=>x.Id==id&&x.VpcId==vpcId)))return BadRequest("Choose subnet(s) and security group(s) in the same VPC.");
        var id=s.Id("alb");db.Add(new LoadBalancer(id,name,vpcId,id+".localcloud.local"));foreach(var sub in subs)db.Add(new AlbSubnet(id,sub,vpcId));foreach(var g in groups)db.Add(new AlbGroup(id,g,vpcId));return Done(id,"Create ALB");
    }
    [HttpPost] public IActionResult Group(string name,string vpcId,string path="/",int intervalSeconds=30){
        if(!s.Vpcs.Any(v=>v.Id==vpcId)||string.IsNullOrWhiteSpace(name)||string.IsNullOrEmpty(path)||!path.StartsWith('/')||path.Contains("..")||path.Contains('?')||intervalSeconds is <1 or >300)return BadRequest("Invalid name, VPC, health path or interval (1–300 seconds).");
        var g=new TargetGroup(s.Id("tg"),name,vpcId,path,intervalSeconds);db.Add(g);return Done(g.Id,"Create target group");
    }
    [HttpPost] public IActionResult Register(string groupId,string instanceId){var g=db.Find<TargetGroup>(groupId);if(g==null)return NotFound();if(!s.Instances.Any(i=>i.Id==instanceId&&i.VpcId==g.VpcId))return BadRequest("Target must belong to group VPC.");if(db.Find<TargetRegistration>(groupId,instanceId)!=null)return Conflict("Already registered.");db.Add(new TargetRegistration(groupId,instanceId,g.VpcId));return Done(groupId,"Register target");}
    [HttpPost] public IActionResult Unregister(string groupId,string instanceId){var r=db.Find<TargetRegistration>(groupId,instanceId);if(r==null)return NotFound();db.Remove(r);return Done(groupId,"Unregister target");}
    [HttpPost] public IActionResult Listener(string albId,string groupId){var alb=db.Find<LoadBalancer>(albId);var group=db.Find<TargetGroup>(groupId);if(alb==null||group==null)return NotFound();if(group.VpcId!=alb.VpcId)return BadRequest("Listener and group must share a VPC.");if(db.Find<HttpListener>(albId,80)!=null)return Conflict("Remove the existing listener first.");db.Add(new HttpListener(albId,groupId,alb.VpcId,80));return Done(albId,"Create HTTP listener");}
    [HttpPost] public IActionResult RemoveListener(string albId){var l=db.Find<HttpListener>(albId,80);if(l==null)return NotFound();db.Remove(l);return Done(albId,"Delete HTTP listener");}
    [HttpPost] public IActionResult DeleteGroup(string groupId){var g=db.Find<TargetGroup>(groupId);if(g==null)return NotFound();if(db.Set<HttpListener>().Any(l=>l.GroupId==groupId))return Conflict("Target group is used by a listener.");db.Remove(g);return Done(groupId,"Delete target group");}
    [HttpPost] public IActionResult Probe(string albId){
        var p=PageData();var alb=p.Balancers.Find(x=>x.Id==albId);if(alb==null)return NotFound();var listener=p.Listeners.Find(x=>x.AlbId==albId && x.Port==80);var group=p.Groups.Find(x=>x.Id==listener?.GroupId);
        var result=AlbTraffic.Request(s,alb,listener,group,s.Subnets.Where(x=>p.Subnets.Any(a=>a.AlbId==albId&&a.SubnetId==x.Id)),s.SecurityGroups.Where(x=>p.Security.Any(a=>a.AlbId==albId&&a.SecurityGroupId==x.Id)),s.Instances.Where(x=>p.Targets.Any(t=>t.GroupId==group?.Id&&t.InstanceId==x.Id)));
        db.Add(new AlbRequestLog{AlbId=albId,TargetId=result.TargetId,Result=result.Content!=null?"200 OK":string.Join("; ",result.Checks.Where(c=>!c.Allowed).Select(c=>c.Name))});return View(result);
    }
}
