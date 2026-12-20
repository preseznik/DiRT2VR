// Compare the complete late grid by native identity. The two sources need not
// enumerate players in the same order. Only publish a complete match.
namespace grid_order {
template<class Player>
bool Revalidate(const Player (&saved)[8],const Player (&live)[8],Player (&out)[8],unsigned n=8) {
    if(n<3 || n>8)return false;
    unsigned used{};
    for(unsigned i=0;i<n;i++) {
        const auto& p=saved[i];
        if(!p.nativeId || p.nativeId>8 || (used&(1u<<p.nativeId)))return false;
        used|=1u<<p.nativeId;
        unsigned j{};
        while(j<n && live[j].nativeId!=p.nativeId)++j;
        if(j==n)return false;
        const auto& q=live[j];
        if(q.root!=p.root || q.identity!=p.identity || q.vehicle!=p.vehicle || q.record!=p.record ||
           q.livery!=p.livery || !(q.choice==p.choice))return false;
    }
    for(unsigned i=0;i<n;i++)out[i]=saved[i];
    return true;
}
}
