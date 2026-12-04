#pragma once
#include <openxr/openxr.h>
#include <algorithm>
#include <array>
#include <cmath>

namespace vr {
// VR photos: each eye's field of view leaves out part of what the other eye sees at its outer
// edge, so side-by-side viewers showed one-eyed borders. A photo widens the left eye on its right
// and the right eye on its left until both cover what either eye saw. The strip comes from a second
// render of the same eye whose view is shifted by exactly that many columns at the same pixel size,
// so its pixels continue the eye's own picture.
struct PhotoWidening {
    unsigned columns{};       // Added to each eye; 0 when the eyes already match (or cannot be widened).
    XrFovf side[2]{};         // The shifted render of each eye.
    float tangents[2][4]{};   // The widened eyes: tangents of the left, right, up and down angles.
};

inline PhotoWidening WidenStereoPhoto(const std::array<XrView,2>& views,unsigned width) {
    PhotoWidening result;
    float l[2],r[2],u[2],d[2];
    for(unsigned i=0;i<2;++i) {
        const auto& fov=views[i].fov;
        l[i]=std::tan(fov.angleLeft);r[i]=std::tan(fov.angleRight);u[i]=std::tan(fov.angleUp);d[i]=std::tan(fov.angleDown);
        result.tangents[i][0]=l[i];result.tangents[i][1]=r[i];result.tangents[i][2]=u[i];result.tangents[i][3]=d[i];
        result.side[i]=fov;
        if(!std::isfinite(l[i]+r[i]+u[i]+d[i]) || r[i]-l[i]<.01f)return result;
    }
    if(width<16)return result;
    // Canted displays: the right eye's yaw relative to the left eye (positive turns it left).
    const auto& a=views[0].pose.orientation;const auto& b=views[1].pose.orientation;
    const float w=a.w*b.w+a.x*b.x+a.y*b.y+a.z*b.z,y=a.w*b.y-a.y*b.w+a.x*b.z-a.z*b.x; // conj(a)*b, w and y.
    const float yaw=std::isfinite(w+y)?2*std::atan2(y,w):0.f;
    const float yawLimit=1.4f;
    // The other eye's outer edge, seen from each eye.
    const float rightEdge=std::tan(std::clamp(std::atan(r[1])-yaw,-yawLimit,yawLimit));
    const float leftEdge=std::tan(std::clamp(std::atan(l[0])+yaw,-yawLimit,yawLimit));
    const float pitch[2]{(r[0]-l[0])/float(width),(r[1]-l[1])/float(width)};
    const float wanted=std::max((rightEdge-r[0])/pitch[0],(l[1]-leftEdge)/pitch[1]);
    if(!std::isfinite(wanted) || wanted<2)return result;
    // At most half an eye more, and no render past 80 degrees from the eye's axis.
    unsigned columns=std::min(unsigned(std::ceil(wanted-.01f)),width/2);
    while(columns && (std::atan(r[0]+columns*pitch[0])>yawLimit || std::atan(l[1]-columns*pitch[1])<-yawLimit))--columns;
    if(columns<2)return result;
    result.columns=columns;
    const float shift[2]{columns*pitch[0],-float(columns)*pitch[1]};
    for(unsigned i=0;i<2;++i) {
        result.side[i].angleLeft=std::atan(l[i]+shift[i]);result.side[i].angleRight=std::atan(r[i]+shift[i]);
    }
    result.tangents[0][1]=r[0]+shift[0];result.tangents[1][0]=l[1]+shift[1];
    return result;
}
}
