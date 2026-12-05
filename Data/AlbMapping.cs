using Microsoft.EntityFrameworkCore;

internal static class AlbMapping
{
    // 複合外部キーに VpcId を含め、ALB と異なる VPC のリソースを関連付けられないようにする。
    public static void Configure(ModelBuilder b){
        var lb=b.Entity<LoadBalancer>();lb.HasIndex(x=>x.DnsName).IsUnique();lb.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        var group=b.Entity<TargetGroup>();group.HasOne<Vpc>().WithMany().HasForeignKey(x=>x.VpcId).OnDelete(DeleteBehavior.Restrict);
        var subnet=b.Entity<AlbSubnet>();subnet.HasKey(x=>new{x.AlbId,x.SubnetId});
        subnet.HasOne<LoadBalancer>().WithMany().HasForeignKey(x=>new{x.AlbId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId});
        subnet.HasOne<Subnet>().WithMany().HasForeignKey(x=>new{x.SubnetId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var sg=b.Entity<AlbGroup>();sg.HasKey(x=>new{x.AlbId,x.SecurityGroupId});
        sg.HasOne<LoadBalancer>().WithMany().HasForeignKey(x=>new{x.AlbId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId});
        sg.HasOne<SecurityGroup>().WithMany().HasForeignKey(x=>new{x.SecurityGroupId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        var reg=b.Entity<TargetRegistration>();reg.HasKey(x=>new{x.GroupId,x.InstanceId});
        reg.HasOne<TargetGroup>().WithMany().HasForeignKey(x=>new{x.GroupId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId});
        reg.HasOne<Instance>().WithMany().HasForeignKey(x=>new{x.InstanceId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId});
        var l=b.Entity<HttpListener>();l.HasKey(x=>new{x.AlbId,x.Port});
        l.HasOne<LoadBalancer>().WithMany().HasForeignKey(x=>new{x.AlbId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId});
        l.HasOne<TargetGroup>().WithMany().HasForeignKey(x=>new{x.GroupId,x.VpcId}).HasPrincipalKey(x=>new{x.Id,x.VpcId}).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AlbRequestLog>().HasOne<LoadBalancer>().WithMany().HasForeignKey(x=>x.AlbId);
    }
}
