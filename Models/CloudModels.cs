// ネットワークとインスタンスの識別情報。同じ VPC に属する関連付けは保存時にも検証される。
public record Vpc(string Id,string Name,string Cidr); public record Subnet(string Id,string Name,string VpcId,string Cidr,string Type);
public record SecurityGroup(string Id,string Name,string VpcId){ public List<InboundRule> Rules {get;}=[]; }
public record InboundRule(string Id,string Type,int Port,Ipv4Block Source);
public class Instance {
    public string Gateway{get;set;}="10.0.1.1"; public int Prefix{get;set;}=24; public string Id{get;set;}=""; public string Name{get;set;}=""; public string Os{get;set;}="Amazon Linux"; public string Type{get;set;}="t3.micro"; public string State{get;set;}="Running"; public string PrivateIp{get;set;}=""; public string PublicIp{get;set;}=""; public string VpcId{get;set;}=""; public string SubnetId{get;set;}=""; public string SecurityGroupId{get;set;}=""; public int? SshPort{get;set;}
    public string? SshPasswordHash { get; set; }
    // CLI から見えるファイルや履歴の実体は Runtime に置く。以下のプロパティは別の状態を持たない。
    public InstanceRuntime Runtime {get;private set;}=new();
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string Cwd {get=>Runtime.Cwd;set=>Runtime.Cwd=value;}
    public List<string> Packages=>Runtime.Packages;
    public Dictionary<string,string> Services=>Runtime.Services;
    public Dictionary<string,string> Files=>Runtime.Files;
    public List<string> History=>Runtime.History;
}
// CLI が操作する仮想環境。ホスト上の実ファイルや実サービスではない。
public class InstanceRuntime {
    public string Cwd{get;set;}="/home/learner";
    public List<string> Packages{get;set;}=[];
    public Dictionary<string,string> Services{get;set;}=[];
    public Dictionary<string,string> Files{get;set;}=new(){{"/etc/os-release","Local Cloud Lab Linux"}};
    public List<string> History{get;set;}=[];
}
public record LabUser(string Name);
public record ActivityItem(string User,string Resource,string Action,DateTime At);
