// 实现这个接口的对象，可以告诉 Motor：当前使用哪条 GravityProfile

public interface IGravityProvider
{
    GravityProfile GetGravityProfile();
}