#pragma once
#include <DirectXPackedVector.h>
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <memory>
#include <utility>
#include <vector>

// Smoke, fire and bursts on external tracks: flat pictures that keep their broad side to the player, drawn from the
// farthest to the nearest, as whatever is seen through has to be. All of a track's cards are one mesh with one picture,
// and every card has the same rows of two vertices, so the indices stay as they are and each frame only the vertices are
// written anew (scenery_motion.h, kind 3). Nothing of the game or of Direct3D in here.
//
// After the marker the vertices hold, as float3 positions:
//   (cards, rows, where a vertex has its texture coordinates: two halves)
//   per card (1 faces the player + 2 slides, pictures, pictures a second), (metres it counts as nearer, radians it may be
//     looked down on before it leans back, rpm), hub (m), unit axis
//   then the cards themselves, rows x 2 vertices each from the foot up, as they stand where nobody moves them.
// A card shows one of `pictures` side by side; one that slides goes along a picture that repeats `pictures` times.
namespace vr {
class SceneryCards {
public:
    // Null when the vertices don't add up to what their head says.
    static std::unique_ptr<SceneryCards> Read(const void* bytes,size_t size,size_t stride) {
        if(stride<16 || size/stride<3)return {};
        const auto data=static_cast<const unsigned char*>(bytes);
        const auto vertex=[&](size_t i) { float f[3];std::memcpy(f,data+i*stride,sizeof f);return Point{f[0],f[1],f[2]}; };
        const Point head=vertex(1);
        if(!(head.x>=1 && head.x<=4000 && head.y>=2 && head.y<=64 && head.z>=12 && head.z+4<=double(stride)))return {};
        auto set=std::unique_ptr<SceneryCards>(new SceneryCards);
        const auto count=size_t(head.x);
        set->rows_=size_t(head.y);set->stride_=stride;set->uv_=size_t(head.z);set->first_=2+4*count;
        if(set->first_+count*set->rows_*2>size/stride)return {};
        set->file_.assign(data,data+size);
        for(size_t i=0;i<count;++i) {
            const Point what=vertex(2+4*i),how=vertex(3+4*i);
            Card card;
            card.faces=int(what.x)&1;card.slides=int(what.x)&2;card.pictures=std::max(1.,what.y);card.rate=what.z;
            card.nearer=how.x;card.leans=how.y;card.speed=how.z*2*kPi/60;
            card.hub=vertex(4+4*i);card.axis=vertex(5+4*i);card.lowest=8;
            for(size_t k=0;k<set->rows_*2;++k) {
                const size_t v=set->first_+i*set->rows_*2+k;
                card.corners.push_back(vertex(v));card.lowest=std::min(card.lowest,double(set->U(v)));
            }
            set->cards_.push_back(std::move(card));
        }
        return set;
    }
    size_t Count() const { return cards_.size(); }
    // The vertices for a player at `eye`. `seconds` moves the cards, `clock` picks their pictures.
    const std::vector<unsigned char>& Place(const double eye[3],double seconds,double clock) {
        const Point player{eye[0],eye[1],eye[2]};
        const size_t corners=rows_*2;
        now_=file_;placed_.resize(cards_.size()*corners);order_.clear();
        for(size_t i=0;i<cards_.size();++i)order_.push_back({Stand(cards_[i],player,seconds,&placed_[i*corners]),i});
        std::stable_sort(order_.begin(),order_.end(),[](const auto& a,const auto& b) { return a.first>b.first; });
        for(size_t slot=0;slot<order_.size();++slot) {
            const size_t i=order_[slot].second,from=first_+i*corners,to=first_+slot*corners;
            const Card& card=cards_[i];
            double along;
            if(card.slides)along=std::fmod(clock*card.rate,1)/card.pictures;
            else {
                along=std::fmod(std::floor(clock*card.rate),card.pictures)/card.pictures;
                if(card.lowest+along>=1)along-=1;
            }
            for(size_t k=0;k<corners;++k) {
                unsigned char* v=now_.data()+(to+k)*stride_;
                std::memcpy(v,file_.data()+(from+k)*stride_,stride_);
                const Point& p=placed_[i*corners+k];
                const float at[3]={float(p.x),float(p.y),float(p.z)};
                std::memcpy(v,at,sizeof at);
                const auto u=DirectX::PackedVector::XMConvertFloatToHalf(float(U(from+k)+along));
                std::memcpy(v+uv_,&u,sizeof u);
            }
        }
        return now_;
    }
private:
    static constexpr double kPi=3.14159265358979323846;
    struct Point {
        double x{},y{},z{};
        Point operator+(const Point& o) const { return {x+o.x,y+o.y,z+o.z}; }
        Point operator-(const Point& o) const { return {x-o.x,y-o.y,z-o.z}; }
        Point operator*(double k) const { return {x*k,y*k,z*k}; }
    };
    struct Card {
        bool faces{},slides{};
        double pictures{},rate{},nearer{},leans{},speed{},lowest{};
        Point hub,axis;
        std::vector<Point> corners;
    };
    static double Dot(const Point& a,const Point& b) { return a.x*b.x+a.y*b.y+a.z*b.z; }
    static Point Cross(const Point& a,const Point& b) { return {a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x}; }
    static double Length(const Point& a) { return std::sqrt(Dot(a,a)); }
    float U(size_t v) const {
        DirectX::PackedVector::HALF half;
        std::memcpy(&half,file_.data()+v*stride_+uv_,sizeof half);
        return DirectX::PackedVector::XMConvertHalfToFloat(half);
    }
    // Where the card's corners are now; returns how far it counts as being from the player.
    double Stand(const Card& card,const Point& player,double seconds,Point* out) const {
        for(size_t k=0;k<card.corners.size();++k)out[k]=card.corners[k];
        if(card.speed!=0) {
            const double angle=card.speed*seconds,c=std::cos(angle),s=std::sin(angle);
            for(size_t k=0;k<card.corners.size();++k) {
                const Point r=out[k]-card.hub;
                out[k]=card.hub+r*c+Cross(card.axis,r)*s+card.axis*(Dot(card.axis,r)*(1-c));
            }
        }
        double nearest=1e30;
        for(size_t r=0;r<rows_;++r)nearest=std::min(nearest,Length((out[2*r]+out[2*r+1])*.5-player));
        if(card.faces)Face(card,player,out);
        return nearest-card.nearer;
    }
    // Turns a card round its own middle line until its broad side is to the player. One that is looked down on (a fire in
    // a pit) also leans back, as far as it takes; it would be seen from above, as a line, otherwise.
    void Face(const Card& card,const Point& player,Point* out) const {
        const Point foot=(out[0]+out[1])*.5,top=(out[2*rows_-2]+out[2*rows_-1])*.5,view=player-foot;
        const Point to=player-(foot+top)*.5;
        const double level=std::hypot(to.x,to.z),lean=std::max(0.,std::atan2(to.y,level)-card.leans),c=std::cos(lean),s=std::sin(lean);
        const Point ahead=level>1e-6 ? Point{to.x/level,0,to.z/level} : Point{0,0,1};
        const auto middle=[&](size_t r) {
            const Point d=(out[2*r]+out[2*r+1])*.5-foot;
            const double along=Dot(d,ahead);
            return foot+d+ahead*(along*(c-1)-d.y*s)+Point{0,d.y*(c-1)+along*s,0};
        };
        Point side{1,0,0},before=middle(0),here=before;
        for(size_t r=0;r<rows_;++r) {
            const Point next=r+1<rows_ ? middle(r+1) : here,across=Cross(next-before,view);
            const double length=Length(across),half=Length(out[2*r+1]-out[2*r])*.5;
            if(length>1e-9)side=across*(1/length);
            out[2*r]=here-side*half;out[2*r+1]=here+side*half;
            before=here;here=next;
        }
    }
    size_t rows_{},stride_{},uv_{},first_{};
    std::vector<unsigned char> file_,now_;
    std::vector<Card> cards_;
    std::vector<Point> placed_;
    std::vector<std::pair<double,size_t>> order_;
};
}
