// ALB とサブネット・セキュリティグループ・ターゲットの関連を表す永続化モデル。
public record LoadBalancer(string Id,string Name,string VpcId,string DnsName);
public record AlbSubnet(string AlbId,string SubnetId,string VpcId);
public record AlbGroup(string AlbId,string SecurityGroupId,string VpcId);
public record TargetGroup(string Id,string Name,string VpcId,string Path,int IntervalSeconds);
public record TargetRegistration(string GroupId,string InstanceId,string VpcId);
// LastTargetId は正常なターゲット間の順送りに使用する。
public record HttpListener(string AlbId,string GroupId,string VpcId,int Port){public string? LastTargetId{get;set;}}
public class AlbRequestLog {public long Id{get;set;} public required string AlbId{get;set;} public string? TargetId{get;set;} public required string Result{get;set;} public DateTime At{get;set;}=DateTime.UtcNow;}
// 診断結果は設定ではなく、現在の状態から都度計算する。
public record TargetHealth(string Id,string Name,string State,string Reason);
public record AlbProbe(string? TargetId,string? Content,IReadOnlyList<AccessCheck> Checks);
