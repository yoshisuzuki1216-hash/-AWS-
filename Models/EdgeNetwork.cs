// Elastic IP はインスタンスに直接関連付けるか、NAT が AllocationId で参照する。
public class ElasticAddress(string id,string ip)
{
    public string Id {get;private set;}=id;
    public string Ip {get;private set;}=ip;
    public string? InstanceId {get;set;}
}
public record NatGateway(string Id,string Name,string SubnetId,string VpcId,string AllocationId);
// ACL はサブネットと方向ごとに番号順で評価する。
public record AclRule(string SubnetId,string Direction,int Number,string Protocol,int Port,string Cidr,bool Allow);
