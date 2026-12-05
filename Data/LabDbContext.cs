using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

// 管理データと仮想インスタンスの状態を SQLite に保存する EF Core モデル。
public class LabDbContext(DbContextOptions<LabDbContext> options):DbContext(options)
{
    public DbSet<LabUser> Users=>Set<LabUser>();
    public DbSet<Vpc> Vpcs=>Set<Vpc>();
    public DbSet<Subnet> Subnets=>Set<Subnet>();
    public DbSet<SecurityGroup> SecurityGroups=>Set<SecurityGroup>();
    public DbSet<Instance> Instances=>Set<Instance>();
    public DbSet<ActivityItem> ActivityLogs=>Set<ActivityItem>();
    internal static readonly Vpc InitialVpc=new("vpc-a7218fd3","main-vpc","10.0.0.0/16");
    internal static readonly Subnet InitialSubnet=new("subnet-82ac891f","public-subnet",InitialVpc.Id,"10.0.1.0/24","Public");
    internal static SecurityGroup InitialGroup=>new("sg-291fa813","web-sg",InitialVpc.Id);

    protected override void OnModelCreating(ModelBuilder b)
    {
        AlbMapping.Configure(b);
        // リソース ID と VpcId を組にした外部キーで、別の VPC のサブネットやセキュリティグループへの関連付けを防ぐ。
        var rds=b.Entity<ManagedDatabase>();rds.HasIndex(x=>x.Name).IsUnique();rds.HasIndex(x=>x.Endpoint).IsUnique();rds.HasOne<Subnet>().WithMany().HasForeignKey(x=>new{x.SubnetId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);rds.HasOne<SecurityGroup>().WithMany().HasForeignKey(x=>new{x.SecurityGroupId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var session=b.Entity<DatabaseSession>();session.HasKey(x=>x.InstanceId);session.HasOne<Instance>().WithMany().HasForeignKey(x=>x.InstanceId);session.HasOne<ManagedDatabase>().WithMany().HasForeignKey(x=>x.DatabaseId);
        b.Entity<DatabaseQueryLog>().HasOne<ManagedDatabase>().WithMany().HasForeignKey(x=>x.DatabaseId);
        var bucket=b.Entity<LabBucket>();bucket.HasKey(x=>x.Name);bucket.HasOne<LabUser>().WithMany().HasForeignKey(x=>x.Owner).OnDelete(DeleteBehavior.Restrict);
        var obj=b.Entity<LabObject>();obj.HasIndex(x=>new{x.Bucket,x.Key}).IsUnique();obj.HasOne<LabBucket>().WithMany().HasForeignKey(x=>x.Bucket).OnDelete(DeleteBehavior.Restrict);
        b.Entity<LabUser>().HasKey(x=>x.Name);
        b.Entity<Vpc>().HasData(InitialVpc);
        // ネットワーク資源の削除制約と一意性を DB 側でも保証する。
        var gateway=b.Entity<InternetGateway>();gateway.ToTable("InternetGateways");
        var attachment=b.Entity<GatewayAttachment>();attachment.ToTable("GatewayAttachments");attachment.HasKey(x=>x.GatewayId);attachment.HasIndex(x=>x.VpcId).IsUnique();
        attachment.HasOne<InternetGateway>().WithMany().HasForeignKey(x=>x.GatewayId).OnDelete(DeleteBehavior.Restrict);
        attachment.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        var table=b.Entity<RouteTable>();table.ToTable("RouteTables");table.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        var route=b.Entity<NetworkRoute>();route.ToTable("Routes");route.HasKey(x=>new{x.TableId,x.Destination});
        var eip=b.Entity<ElasticAddress>();eip.HasIndex(x=>x.Ip).IsUnique();eip.HasIndex(x=>x.InstanceId).IsUnique();
        eip.HasOne<Instance>().WithMany().HasForeignKey(x=>x.InstanceId).OnDelete(DeleteBehavior.SetNull);
        var nat=b.Entity<NatGateway>();nat.HasIndex(x=>x.AllocationId).IsUnique();
        nat.HasOne<ElasticAddress>().WithMany().HasForeignKey(x=>x.AllocationId).OnDelete(DeleteBehavior.Restrict);
        nat.HasOne<Subnet>().WithMany().HasForeignKey(x=>new{x.SubnetId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        route.HasOne<NatGateway>().WithMany().HasForeignKey(x=>new{x.NatId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var acl=b.Entity<AclRule>();acl.HasKey(x=>new{x.SubnetId,x.Direction,x.Number});acl.HasOne<Subnet>().WithMany().HasForeignKey(x=>x.SubnetId).OnDelete(DeleteBehavior.Cascade);
        route.HasOne<RouteTable>().WithMany().HasForeignKey(x=>new{x.TableId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        route.HasOne<GatewayAttachment>().WithMany().HasForeignKey(x=>new{x.GatewayId,x.VpcId}).HasPrincipalKey(x=>new{x.GatewayId,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var assoc=b.Entity<SubnetRouteTableAssociation>();assoc.ToTable("SubnetRouteTableAssociations");assoc.HasKey(x=>x.SubnetId);
        assoc.HasOne<RouteTable>().WithMany().HasForeignKey(x=>new{x.TableId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        assoc.HasOne<Subnet>().WithMany().HasForeignKey(x=>new{x.SubnetId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var sub=b.Entity<Subnet>();sub.HasData(InitialSubnet);
        sub.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        var sg=b.Entity<SecurityGroup>();sg.HasData(InitialGroup);
        sg.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        sg.HasMany(x=>x.Rules).WithOne().HasForeignKey("SecurityGroupId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        var rule=b.Entity<InboundRule>();rule.ToTable("InboundRules");rule.Property(x=>x.Source).HasConversion(x=>x.ToString(),x=>ParseSource(x));
        rule.HasIndex("SecurityGroupId",nameof(InboundRule.Port),nameof(InboundRule.Source)).IsUnique();
        var vm=b.Entity<Instance>();vm.HasIndex(x=>x.PrivateIp).IsUnique();
        vm.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        vm.HasOne<Subnet>().WithMany().HasForeignKey(x=>new{x.SubnetId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        vm.HasOne<SecurityGroup>().WithMany().HasForeignKey(x=>new{x.SecurityGroupId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        vm.Ignore(x=>x.Files).Ignore(x=>x.Services).Ignore(x=>x.Packages).Ignore(x=>x.History);
        vm.OwnsOne(x=>x.Runtime,r=>{
            r.ToTable("InstanceRuntime");r.WithOwner().HasForeignKey("InstanceId");
            JsonColumn(r.Property(x=>x.Packages));JsonColumn(r.Property(x=>x.History));
            JsonColumn(r.Property(x=>x.Files));JsonColumn(r.Property(x=>x.Services));
        });
        var log=b.Entity<ActivityItem>();log.Property<long>("Id").ValueGeneratedOnAdd();log.HasKey("Id");
        log.HasOne<LabUser>().WithMany().HasForeignKey(x=>x.User).OnDelete(DeleteBehavior.Restrict);
    }
    static Ipv4Block ParseSource(string value)=>Ipv4Block.TryParseSource(value,out var block)?block:throw new FormatException("Invalid stored Source CIDR.");
    static string Encode<T>(T value)=>JsonSerializer.Serialize(value);
    static T Decode<T>(string value)=>JsonSerializer.Deserialize<T>(value)!;
    static void JsonColumn<T>(PropertyBuilder<T> p) where T:class
    {
        // リストや辞書は同じ参照のまま更新されるため、変更追跡には JSON の内容を比較し、元の値も複製して保持する。
        p.HasConversion(x=>Encode(x),x=>Decode<T>(x)).Metadata.SetValueComparer(new ValueComparer<T>(
            (a,b)=>Encode(a)==Encode(b),x=>Encode(x).GetHashCode(),x=>Decode<T>(Encode(x))));
    }
}
