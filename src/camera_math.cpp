#include "camera_math.h"
#include <cmath>
#include <algorithm>
#include <stdexcept>

namespace vr {
namespace {
XrQuaternionf Normalize(XrQuaternionf q) {
    const float length=std::sqrt(q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w);
    if(!std::isfinite(length) || length<0.001f) throw std::runtime_error("invalid eye orientation");
    return {q.x/length,q.y/length,q.z/length,q.w/length};
}
XrQuaternionf Multiply(XrQuaternionf a,XrQuaternionf b) {
    return {a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,a.w*b.y-a.x*b.z+a.y*b.w+a.z*b.x,
        a.w*b.z+a.x*b.y-a.y*b.x+a.z*b.w,a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z};
}
XrVector3f Rotate(XrQuaternionf q,XrVector3f v) {
    const auto result=Multiply(Multiply(q,{v.x,v.y,v.z,0}),{-q.x,-q.y,-q.z,q.w});
    return {result.x,result.y,result.z};
}
}
XrPosef CenterPose(const std::array<XrView,2>& views) {
    const auto& a=views[0].pose; const auto& b=views[1].pose;
    const auto q=Normalize(a.orientation),r=Normalize(b.orientation);
    const float sign=q.x*r.x+q.y*r.y+q.z*r.z+q.w*r.w<0 ? -1.f : 1.f;
    return {Normalize({q.x+sign*r.x,q.y+sign*r.y,q.z+sign*r.z,q.w+sign*r.w}),
        {(a.position.x+b.position.x)*.5f,(a.position.y+b.position.y)*.5f,(a.position.z+b.position.z)*.5f}};
}
XrPosef RecenterPose(const XrPosef& center,const XrPosef& previous) {
    if(!std::isfinite(center.position.x) || !std::isfinite(center.position.y) || !std::isfinite(center.position.z))
        throw std::runtime_error("invalid recenter position");
    const auto forward=Rotate(Normalize(center.orientation),{0,0,-1});
    // Looking almost vertically has no reliable horizontal heading. Keep the
    // last recentered heading while still accepting the new seated position.
    auto heading=previous.orientation;
    if(forward.x*forward.x+forward.z*forward.z>=.0001f) {
        const float yaw=std::atan2(-forward.x,-forward.z);
        heading={0,std::sin(yaw*.5f),0,std::cos(yaw*.5f)};
    }
    return {heading,center.position};
}
XrPosef RelativePose(const XrPosef& reference,const XrPosef& eye) {
    const auto q=Normalize(reference.orientation);
    const XrQuaternionf inverse{-q.x,-q.y,-q.z,q.w};
    return {Normalize(Multiply(inverse,Normalize(eye.orientation))),
        Rotate(inverse,{eye.position.x-reference.position.x,eye.position.y-reference.position.y,eye.position.z-reference.position.z})};
}
XrPosef ScreenPose(const XrPosef& reference,float distance) {
    const auto q=Normalize(reference.orientation);
    const auto offset=Rotate(q,{0,0,-distance});
    return {q,{reference.position.x+offset.x,reference.position.y+offset.y,reference.position.z+offset.z}};
}
std::array<XrVector4f,4> QuadClipCorners(const XrView& eye,const XrPosef& pose,XrExtent2Df size,float nearPlane,float farPlane) {
    for(float angle:{eye.fov.angleLeft,eye.fov.angleRight,eye.fov.angleUp,eye.fov.angleDown})
        if(!std::isfinite(angle) || std::abs(angle)>1.55f) throw std::runtime_error("invalid eye FOV");
    const float l=std::tan(eye.fov.angleLeft),r=std::tan(eye.fov.angleRight),u=std::tan(eye.fov.angleUp),d=std::tan(eye.fov.angleDown);
    if(r-l<.01f || u-d<.01f || !(nearPlane>0) || !(farPlane>nearPlane) || !(size.width>0) || !(size.height>0) ||
       !std::isfinite(size.width) || !std::isfinite(size.height)) throw std::runtime_error("invalid quad view");
    const auto q=Normalize(pose.orientation),e=Normalize(eye.pose.orientation);
    const XrQuaternionf inverse{-e.x,-e.y,-e.z,e.w};
    std::array<XrVector4f,4> corners{};
    for(unsigned i=0;i<4;++i) {
        const auto offset=Rotate(q,{(i&1 ? .5f : -.5f)*size.width,(i&2 ? -.5f : .5f)*size.height,0});
        // In view space the eye looks down -z; clip w is the distance ahead.
        const auto v=Rotate(inverse,{pose.position.x+offset.x-eye.pose.position.x,pose.position.y+offset.y-eye.pose.position.y,
                                     pose.position.z+offset.z-eye.pose.position.z});
        if(!std::isfinite(v.x) || !std::isfinite(v.y) || !std::isfinite(v.z)) throw std::runtime_error("invalid quad position");
        corners[i]={(2*v.x+(r+l)*v.z)/(r-l),(2*v.y+(u+d)*v.z)/(u-d),(farPlane*v.z+nearPlane*farPlane)/(nearPlane-farPlane),-v.z};
    }
    return corners;
}
XrPosef OffsetPose(const XrPosef& pose,XrVector3f localOffset) {
    const auto q=Normalize(pose.orientation);
    const auto offset=Rotate(q,localOffset);
    return {q,{pose.position.x+offset.x,pose.position.y+offset.y,pose.position.z+offset.z}};
}
bool CockpitCameraCandidate(const float* a,const float* b,float nearPlane) {
    // Verified cockpit XML/live records use 0.075; trailer cameras use 0.2,
    // bumper cameras 0.1 and the sampled replay cameras approximately 0.05.
    // The accepted F2004 cockpit uses 0.04; its launcher session selects that
    // exact value without widening the stock-camera filter.
    return std::abs(a[21]-nearPlane)<.00001f && std::abs(b[21]-nearPlane)<.00001f;
}
void ApplyEyePose(float* camera,const XrPosef& pose,float unitsPerMetre) {
    if(!std::isfinite(unitsPerMetre) || unitsPerMetre<=0 ||
       !std::isfinite(pose.position.x) || !std::isfinite(pose.position.y) || !std::isfinite(pose.position.z))
        throw std::runtime_error("invalid eye translation or world scale");
    const auto q=Normalize(pose.orientation);
    const std::array<float,3> right{-camera[8],-camera[9],-camera[10]},up{camera[4],camera[5],camera[6]},back{-camera[12],-camera[13],-camera[14]};
    const auto x=Rotate(q,{1,0,0}),y=Rotate(q,{0,1,0}),z=Rotate(q,{0,0,1});
    for(unsigned i=0;i<3;++i) {
        const auto world=[&](XrVector3f v) { return right[i]*v.x+up[i]*v.y+back[i]*v.z; };
        camera[4+i]=world(y); camera[8+i]=-world(x); camera[12+i]=-world(z);
        camera[16+i]+=unitsPerMetre*world(pose.position);
    }
}
void ApplyFov(float* projection,const XrFovf& fov) {
    for(float angle:{fov.angleLeft,fov.angleRight,fov.angleDown,fov.angleUp})
        if(!std::isfinite(angle) || std::abs(angle)>1.55f) throw std::runtime_error("invalid eye FOV");
    const float l=std::tan(fov.angleLeft),r=std::tan(fov.angleRight),d=std::tan(fov.angleDown),u=std::tan(fov.angleUp);
    if(r-l<0.01f || u-d<0.01f || projection[11]!=-1.f || projection[15]!=0.f)
        throw std::runtime_error("unsupported eye projection");
    projection[0]=2/(r-l); projection[5]=2/(u-d);
    projection[8]=(r+l)/(r-l); projection[9]=(u+d)/(u-d);
}
void MultiplyMatrices(const float* a,const float* b,float* result) {
    std::array<float,16> product{};
    for(unsigned r=0;r<4;++r) for(unsigned c=0;c<4;++c)
        for(unsigned k=0;k<4;++k) product[4*r+c]+=a[4*r+k]*b[4*k+c];
    for(unsigned i=0;i<16;++i) result[i]=product[i];
}
bool VisibilityBox(const float* a,const float* b,float* matrix,const float* originalFrustum) {
    for(const float* camera:{a,b}) {
        for(unsigned i:{16u,17u,18u,22u}) if(!std::isfinite(camera[i])) return false;
        if(camera[22]<25 || camera[22]>5000) return false;
    }
    // Include either original camera and head/eye translation margin. Keep the
    // engine's distance/LOD logic; this replaces only the directional frustum.
    float range=std::max(a[22],b[22]);
    if(originalFrustum) {
        // Native volumes contain six float4 planes, then eight padded XYZ corners.
        // Track overrides can extend them beyond the camera record's default far
        // value. Enclose their radius so turning the head cannot cut that scenery.
        for(unsigned at=24;at<56;at+=4) {
            std::array<double,3> delta;
            for(unsigned axis=0;axis<3;++axis)
                delta[axis]=double(originalFrustum[at+axis])-(double(a[16+axis])+b[16+axis])*.5;
            const double radius=std::hypot(delta[0],delta[1],delta[2]);
            if(!std::isfinite(radius) || radius>100000.) return false;
            range=std::max(range,float(radius));
        }
    }
    range+=8.f;
    std::array<float,16> result{};
    for(unsigned axis=0;axis<3;++axis) {
        const float center=(a[16+axis]+b[16+axis])*.5f;
        const float extent=range+std::abs(a[16+axis]-b[16+axis])*.5f;
        const float scale=(axis==2 ? -1.f : 1.f)/extent;
        result[axis*5]=scale; result[12+axis]=-center*scale;
    }
    result[15]=1;
    for(unsigned i=0;i<16;++i) matrix[i]=result[i];
    return true;
}
bool FrustumEyeBox(const float* originalFrustum,float* matrix) {
    // The four nearest-together corners are the near quad, just ahead of the eye.
    std::array<std::array<double,3>,8> corner;
    for(unsigned i=0;i<8;++i) for(unsigned axis=0;axis<3;++axis) {
        corner[i][axis]=originalFrustum[24+i*4+axis];
        if(!std::isfinite(corner[i][axis]) || std::abs(corner[i][axis])>1e6) return false;
    }
    auto distance=[&](unsigned i,unsigned j) {
        return std::hypot(corner[i][0]-corner[j][0],corner[i][1]-corner[j][1],corner[i][2]-corner[j][2]);
    };
    unsigned nearMask{}; double nearSpan=1e300,farSpan{};
    for(unsigned mask=0;mask<256;++mask) {
        unsigned count{};
        for(unsigned i=0;i<8;++i) count+=mask>>i&1;
        if(count!=4) continue;
        double span{},rest{};
        for(unsigned i=0;i<8;++i) for(unsigned j=i+1;j<8;++j) {
            const bool a=mask>>i&1,b=mask>>j&1;
            if(a && b) span=std::max(span,distance(i,j));
            else if(!a && !b) rest=std::max(rest,distance(i,j));
        }
        if(span<nearSpan) { nearSpan=span; farSpan=rest; nearMask=mask; }
    }
    std::array<double,3> eye{},far{};
    for(unsigned i=0;i<8;++i) for(unsigned axis=0;axis<3;++axis)
        ((nearMask>>i&1) ? eye : far)[axis]+=corner[i][axis]/4;
    const double range=std::hypot(far[0]-eye[0],far[1]-eye[1],far[2]-eye[2]);
    if(!(farSpan>nearSpan*4) || !(range>=25) || range>100000.) return false;
    // Keep the pass's own distance; the margin covers the near plane and head motion.
    const float extent=float(range)+8.f;
    std::array<float,16> result{};
    for(unsigned axis=0;axis<3;++axis) {
        const float scale=(axis==2 ? -1.f : 1.f)/extent;
        result[axis*5]=scale; result[12+axis]=-float(eye[axis])*scale;
    }
    result[15]=1;
    for(unsigned i=0;i<16;++i) matrix[i]=result[i];
    return true;
}
}
