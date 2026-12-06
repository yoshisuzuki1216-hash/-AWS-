// GatewayId と NatId がともに null のルートは VPC 内のローカル経路を表す。
public record InternetGateway(string Id,string Name);
public record GatewayAttachment(string GatewayId,string VpcId);
public record RouteTable(string Id,string Name,string VpcId);
public record NetworkRoute(string TableId,string Destination,string VpcId,string? GatewayId,string? NatId=null);
public class SubnetRouteTableAssociation(string subnetId,string tableId,string vpcId)
{
    public string SubnetId {get;private set;}=subnetId;
    public string TableId {get;set;}=tableId;
    public string VpcId {get;private set;}=vpcId;
}
// デフォルトルートと同じ VPC へのゲートウェイ接続が揃ったときに公開経路とする。
public record SubnetPath(RouteTable? Table,NetworkRoute? DefaultRoute,GatewayAttachment? Attachment)
{
    public bool IsPublic=>Attachment!=null;
}
