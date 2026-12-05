using Microsoft.AspNetCore.Mvc;
// 仮想インスタンスの作成・状態遷移と Web 疎通画面を扱う。
public class InstancesController:Controller
{
    private readonly CloudStore s;
    private readonly SshServerService? sshServer;
    private SshPasswordManager sshPasswordManager;

    public InstancesController(CloudStore store)
    {
        s=store;
        sshPasswordManager=new SshPasswordManager();
    }

    public InstancesController(CloudStore store,SshServerService sshServer):this(store)
    {
        this.sshServer=sshServer;
    }

    [Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructor]
    public InstancesController(CloudStore store,SshServerService sshServer,SshPasswordManager sshPasswordManager):this(store,sshServer)
    {
        this.sshPasswordManager=sshPasswordManager;
    }

    [HttpGet] public IActionResult Index()=>View(s);
    [HttpPost] public IActionResult Create(string name,string os,string type,string vpcId,string subnetId,string securityGroupId,bool assignPublicIp=true,string? sshPassword=null,string? confirmSshPassword=null)
    {
        var newInstance=new Instance();
        if(!sshPasswordManager.TryHashPassword(newInstance,sshPassword,confirmSshPassword,out var sshPasswordHash))
            return BadRequest("SSH password must be at least 8 characters and match the confirmation.");
        var subnet=s.Subnets.Find(x=>x.Id==subnetId && x.VpcId==vpcId);
        if(string.IsNullOrWhiteSpace(name) || os is not ("Amazon Linux" or "Ubuntu") || type is not ("t3.micro" or "t3.small" or "t3.medium") || subnet==null || !s.SecurityGroups.Any(x=>x.Id==securityGroupId && x.VpcId==vpcId) || !Ipv4Block.TryParse(subnet.Cidr,out var block)) return BadRequest("Check the name, OS, type and VPC associations.");
        var used=s.Instances.Select(x=>x.PrivateIp).ToHashSet();
        // サブネットの先頭 4 アドレスと末尾は予約し、その間の未使用アドレスだけを割り当てる。
        string? ip=Enumerable.Range(4,(int)(block.Last-block.First)-4).Select(n=>Ipv4Block.Address(block.First+(uint)n)).FirstOrDefault(a=>!used.Contains(a));
        var pub=!s.Resolve(subnet.Id,vpcId).IsPublic || !assignPublicIp?"—":Enumerable.Range(1,254).Select(n=>$"192.0.2.{n}").FirstOrDefault(a=>!s.Instances.Any(x=>x.PublicIp==a));
        if(ip==null || pub==null) return Conflict("No simulated addresses available.");
        var usedSshPorts=s.Instances.Where(x=>x.SshPort.HasValue).Select(x=>x.SshPort!.Value).ToHashSet();
        var sshPort=Enumerable.Range(2201,99).FirstOrDefault(port=>!usedSshPorts.Contains(port));
        var i=new Instance{Id=s.Id("i"),Name=name,Os=os,Type=type,VpcId=vpcId,SubnetId=subnetId,SecurityGroupId=securityGroupId,PrivateIp=ip,PublicIp=pub,Gateway=Ipv4Block.Address(block.First+1),Prefix=block.Prefix,SshPort=sshPort==0?null:sshPort,SshPasswordHash=sshPasswordHash};
        s.Instances.Add(i);s.Log(UserName(),i.Id,"Create");
        s.Save();
        if(i.State=="Running" && i.SshPort.HasValue && sshServer is not null)
            sshServer.StartInstanceAsync(i.Id,HttpContext.RequestAborted).GetAwaiter().GetResult();
        return RedirectToAction("Index");
    }
    [HttpGet] public IActionResult Detail(string id)=>s.Instances.Find(x=>x.Id==id) is {} i?View(i):NotFound();
    [HttpPost] public IActionResult SetSshPassword(string id,string? newPassword,string? confirmPassword)
    {
        var instance=s.Instances.Find(x=>x.Id==id);
        if(instance is null)return NotFound();
        if(!sshPasswordManager.TryHashPassword(instance,newPassword,confirmPassword,out var passwordHash))
            return BadRequest("SSH password must be at least 8 characters and match the confirmation.");

        instance.SshPasswordHash=passwordHash;
        s.Save();
        return RedirectToAction("Detail",new{id});
    }
    [HttpGet] public IActionResult Web(string id)=>s.Instances.Find(x=>x.Id==id) is {} i?View(WebAccess.Evaluate(s,i)):NotFound();
    [HttpPost] public IActionResult Action(string id,string op)
    {
        var i=s.Instances.Find(x=>x.Id==id); if(i==null)return NotFound();
        // 再起動は実行中のみ受け付ける模擬操作で、仮想ファイルなどは消去しない。
        var startListener=false;
        switch(op){
            case "terminate":break;
            case "start" when i.State=="Stopped": i.State="Running";startListener=true;break;
            case "stop" when i.State=="Running": i.State="Stopped";break;
            case "reboot" when i.State=="Running": startListener=true;break;
            case "start" or "stop" or "reboot":return Conflict("Operation unavailable in this state.");
            default:return BadRequest("Unknown operation.");
        }

        if(op is "terminate" or "reboot")
            sshServer?.StopInstanceAsync(id,HttpContext.RequestAborted).GetAwaiter().GetResult();

        if(op=="terminate")
            s.RemoveInstance(i);
        s.Log(UserName(),id,op);
        s.Save();

        if(op=="stop")
            sshServer?.StopInstanceAsync(id,HttpContext.RequestAborted).GetAwaiter().GetResult();

        if(startListener && sshServer is not null)
            sshServer.StartInstanceAsync(id,HttpContext.RequestAborted).GetAwaiter().GetResult();

        return op=="terminate"?RedirectToAction("Index"):RedirectToAction("Detail",new{id});
    }
    string UserName()=>HttpContext.Session.GetString("user")!;
}
