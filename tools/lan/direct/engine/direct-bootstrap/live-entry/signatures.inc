// After the executable digest check, also check the live instructions and
// tables used by the late transition. Normalize PE HIGHLOW relocations first.
namespace entry_code {
struct Region { U32 address, size, offset, count; unsigned long long fingerprint; };
template<class Read,size_t N>
bool Check(Read read,U32 image,const Region (&regions)[N],const unsigned short* relocations) {
    if(image<0x10000 || image>0x70000000)return false;
    for(const auto& region:regions) {
        unsigned long long hash=14695981039346656037ull;
        U32 relocation=0;
        for(U32 i=0;i<region.size;) {
            U32 word{};
            if(!read(image+region.address-0x400000+i,word))return false;
            U32 bytes=1;
            if(relocation<region.count && i==relocations[region.offset+relocation]){
                word-=image-0x400000;
                bytes=4;
                ++relocation;
            }
            for(unsigned j=0;j<bytes;j++,i++){
                hash=(hash^(word&255))*1099511628211ull;
                word>>=8;
            }
        }
        if(hash!=region.fingerprint || relocation!=region.count)return false;
    }
    return true;
}
template<class Read> bool record(Read read,U32 image) {
    static constexpr Region regions[]{
        {0x80f990,28,0,0,0xaab27de1a2daa6b6ull},
        {0x827f10,107,0,0,0x3b68bcd4666a773aull},
        {0x8305a0,247,0,1,0x0a8f5ce9bd820f71ull},
        {0x84ebc0,377,1,4,0x5ddd706cd137182cull},
    };
    static constexpr unsigned short offsets[]{
        149,34,106,170,207,
    };
    return Check(read,image,regions,offsets);
}
template<class Read> bool mode(Read read,U32 image) {
    static constexpr Region regions[]{
        {0x73ae50,220,0,15,0xa07996d90a5f6d46ull},
        {0x750fc0,140,15,1,0xd1da87e0884d4035ull},
        {0x7a98d0,80,16,0,0x986d7e10e8d6f2c0ull},
        {0x7bf050,360,16,12,0x39f2526ad751516aull},
        {0x7bf1c0,93,28,2,0x82c265ff57dd8623ull},
        {0x7f2e50,107,30,3,0x9cfaec63cb129378ull},
        {0x809de0,100,33,2,0x04dd34c65f33dbafull},
        {0x800d90,3,35,0,0x69aeb01c23d2a0a9ull},
        {0x7da850,694,35,14,0x0e2908ba2aff0c83ull},
        {0xdae8e0,19,49,0,0xdbd4ecbf29a49f3full},
        {0x1331558,92,49,23,0xde29aee25cd4530bull},
        {0x754a60,240,72,2,0x7efee748ba0695f8ull},
        {0x808f20,77,74,0,0x15bfb9411e295867ull},
        {0x8031b0,624,74,1,0x30fe2fb46657e947ull},
        {0x796050,624,75,1,0x07bab0fbe396c753ull},
    };
    static constexpr unsigned short offsets[]{
        22,33,45,58,64,71,120,188,192,196,200,204,208,212,216,20,30,60,84,303,
        328,332,336,340,344,348,352,356,42,69,23,49,83,29,75,45,75,159,166,173,
        206,243,347,379,421,461,494,621,665,0,4,8,12,16,20,24,28,32,36,40,
        44,48,52,56,60,64,68,72,76,80,84,88,79,116,6,6,
    };
    return Check(read,image,regions,offsets);
}
template<class Read> bool rebuild(Read read,U32 image) {
    static constexpr Region regions[]{
        {0x4439f0,33,0,1,0xd9030077de9c561bull},
        {0x44e9c0,267,1,0,0x4a66f40bb3ab436bull},
        {0x452c80,33,1,1,0xd9030077de9c561bull},
        {0x454d00,198,2,0,0x5e0aa5fec02abe4eull},
        {0x5281c0,21,2,0,0xb7bfb6b2305d5839ull},
        {0x52fa30,311,2,4,0x3738f53667752b1eull},
        {0x531040,99,6,0,0xb66238c8be5b3f99ull},
        {0x534a90,184,6,1,0x3d0b8485ccc6f4bcull},
        {0x593d30,56,7,1,0xa7ac8eeaa116c9a6ull},
        {0x735310,29,8,0,0x5c4daf855c962ddeull},
        {0x735330,139,8,4,0x8ad69ceaaff58bacull},
        {0x754a60,230,12,2,0x890d432aab8e61e0ull},
        {0x773000,19,14,0,0xda2004c029403fffull},
        {0x778550,30,14,0,0x0dc28326ad8adcf7ull},
        {0x778570,47,14,0,0x37084f34822c873full},
        {0x77b990,86,14,3,0x21f82e25674bb511ull},
        {0x77ec20,48,17,0,0xeeee3a4dc5b01eaeull},
        {0x78b240,43,17,1,0x2493299ea2670d59ull},
        {0x78b4d0,46,18,0,0x9fa163bf658f4e8dull},
        {0x794320,86,18,1,0x9acdad0272087af0ull},
        {0x796050,388,19,1,0x1ce0f8b8f8068f60ull},
        {0x7961ed,204,20,0,0x26f4f3e38294e5a6ull},
        {0x79d160,50,20,0,0xc28fb0f6675a2eb6ull},
        {0x7bea70,114,20,0,0x0564b47383ad2a0eull},
        {0x7beba0,58,20,0,0x6af800baa42a4d0bull},
        {0x7bec90,652,20,8,0x5970cb3afb438cb7ull},
        {0x7bf050,88,28,3,0xebf0970d008cbf8cull},
        {0x7bf103,148,31,1,0x608ad07834fa7cbbull},
        {0x7bf250,93,32,2,0xf36adaaf29431253ull},
        {0x7c1db0,60,34,0,0x46be0d7571c3a5b8ull},
        {0x7c79a0,985,34,17,0x6dc181a1a101acedull},
        {0x7cd8a0,88,51,1,0x5d8c068876f22c51ull},
        {0x7cf670,100,52,1,0xb74f451ca642ffcdull},
        {0x7d13a0,128,53,2,0xc37f830eb8c448f7ull},
        {0x7d1540,138,55,3,0x49f345cfb7baa5e8ull},
        {0x7d1840,65,58,0,0x1223be148189f316ull},
        {0x7d18e0,94,58,2,0x28a8f11035bb0daaull},
        {0x7d19c0,85,60,0,0x687b99c016d331cbull},
        {0x7d1a20,171,60,0,0xce6fd994e9cffb87ull},
        {0x7dab10,196,60,3,0xbc854b821348c600ull},
        {0x7dc120,383,63,5,0xac50d9cceeaf4f9eull},
        {0x7df0c0,65,68,0,0x30c7c530c448c4abull},
        {0x7f0e10,30,68,0,0x0dc28326ad8adcf7ull},
        {0x7f0e30,47,68,0,0x9594547415c34389ull},
        {0x7f2f50,111,68,3,0x0cad39e5f05b8e31ull},
        {0x7f4e50,48,71,0,0x07cf4c3d8839be85ull},
        {0x7f8990,140,71,8,0xc5139e16941bd54eull},
        {0x7f9690,69,79,1,0x6425c82e8d530dbcull},
        {0x7fc2c0,30,80,0,0x0dc28326ad8adcf7ull},
        {0x7fc2e0,47,80,0,0x35e6344cb8bb01dcull},
        {0x7fc550,48,80,0,0x033b1268e094e55bull},
        {0x7fccd0,22,80,0,0x96ae4e03bf2ef81full},
        {0x7ffc60,46,80,0,0x9fa163bf658f4e8dull},
        {0x8003b0,46,80,0,0x9fa163bf658f4e8dull},
        {0x803420,388,80,1,0x0490a2f6dd710f9eull},
        {0x8035bd,204,81,0,0xb07152dc2f5835c0ull},
        {0x805400,388,81,1,0x752fe92f33bceec8ull},
        {0x80559d,204,82,0,0xb8ead627e06d0d0dull},
        {0x808f70,77,82,0,0x629b80680516e73dull},
        {0x8095f0,77,82,0,0xb1cdde03f0779f8eull},
        {0x809e50,100,82,2,0xde52111f1459040full},
        {0x823160,59,84,0,0xa30b8090414c78feull},
        {0x82db00,319,84,11,0x0604d4f77c373bb5ull},
        {0x842520,47,95,0,0x3131f09b11bc2f87ull},
        {0x84f200,643,95,12,0x04cb275ca6d2ce3full},
        {0x86a440,4,107,0,0x1d6faef6ff900168ull},
        {0x87c9f0,6,107,1,0xe9a91b04746a3319ull},
        {0x87ca10,4,108,0,0x573022fcd7d21c69ull},
        {0x884c20,21,108,0,0xb7bfb6b2305d5839ull},
        {0x887050,21,108,0,0xb7bfb6b2305d5839ull},
        {0x893100,311,108,4,0x1ec48a895fe7753full},
        {0x89a000,311,112,4,0x6930ad0999226375ull},
        {0x8a0ba0,99,116,0,0x74b244c3ca0a0bc5ull},
        {0x8a3870,99,116,0,0xaa5b29f7eef36fbfull},
        {0x8aaf40,184,116,1,0x332284e4026be6ccull},
        {0x8af310,184,117,1,0x3386accd4b11c859ull},
        {0x8b04f0,6,118,1,0x1e89338befde0925ull},
        {0x8b5790,56,119,1,0x630847797b3b5549ull},
        {0xaecbf0,7,120,1,0xfd1bcf26fa28569bull},
        {0xb05dc0,28,121,0,0x4fec022b1bb85ef2ull},
        {0xb05f20,28,121,0,0x4fec022b1bb85ef2ull},
        {0xb28310,102,121,2,0x7e4c1e2a286dde1dull},
        {0xb39510,243,123,2,0x22041423b8b48f9bull},
        {0xced580,29,125,1,0xb56c308eefabed7aull},
        {0xced6d0,19,126,0,0x5044d3d42dfe7af2ull},
        {0xdae8e0,19,126,0,0xdbd4ecbf29a49f3full},
        {0xeb9cf0,28,126,0,0xc7c4f6d84a309beeull},
        {0x11d5850,1083,126,47,0x03c6e6aa394b6251ull},
        {0x11d9ac6,117,173,0,0x401dfa8ffc792418ull},
        {0x132a398,8,173,2,0xcb867822a2c9552eull},
        {0x132a4ac,8,175,2,0xfc696ca0fcc34f3dull},
        {0x132eb0c,4,177,0,0x4b72c77f9c5d0918ull},
        {0x1330df8,28,177,7,0x899dbf1d6a337a73ull},
        {0x1330efc,28,184,7,0xee39b01a2aea16ffull},
        {0x1330fec,28,191,7,0x99952810af43b056ull},
        {0x1334530,4,198,1,0xeb63d0934220a4dfull},
        {0x1334b8c,4,199,1,0x7ac15b37072fd85dull},
        {0x1334ba4,4,200,1,0x7382df087c931ff8ull},
        {0x13359ac,4,201,1,0x28a7663ad0ab4deaull},
        {0x1335de4,4,202,1,0x48f3587c35e508ebull},
        {0x13600a8,8,203,0,0x33d11b04856839c4ull},
    };
    static constexpr unsigned short offsets[]{
        13,13,42,92,138,192,35,15,10,29,72,110,79,116,16,34,62,5,5,6,
        6,241,274,344,433,466,531,625,30,60,84,124,42,69,43,68,216,238,271,401,
        478,511,560,745,764,803,865,895,922,937,955,30,30,54,84,54,84,121,23,53,
        4,56,78,28,53,96,227,243,23,49,87,25,49,62,75,88,101,114,127,23,
        6,6,29,75,74,105,154,185,208,217,229,242,248,255,292,88,117,123,239,305,
        340,382,409,486,504,511,586,1,42,92,138,192,42,92,138,192,35,35,1,15,
        2,54,83,12,235,7,42,95,120,127,135,140,144,148,189,227,257,264,268,272,
        276,280,284,288,292,366,372,376,380,384,486,497,524,531,536,540,544,577,619,669,
        676,680,684,688,692,696,700,704,778,784,788,792,796,0,4,0,4,0,4,8,
        12,16,20,24,0,4,8,12,16,20,24,0,4,8,12,16,20,24,0,0,
        0,0,0,
    };
    return Check(read,image,regions,offsets);
}
template<class Read> bool transition(Read read,U32 image) {
    static constexpr Region regions[]{
        {0x831d40,75,0,1,0x7e6d402b13c90babull},
        {0x454d00,198,1,0,0x5e0aa5fec02abe4eull},
        {0x44e9c0,267,1,0,0x4a66f40bb3ab436bull},
        {0x83ea20,118,1,1,0xc3d574e8525378aeull},
        {0x83ed80,86,2,0,0xd5aa5aeab02d45bbull},
        {0x8b9800,5,2,0,0x7654db6d8b3f3376ull},
        {0x8bffe0,411,2,2,0x013dedb82da5046aull},
        {0x8c18e0,5,4,0,0x7654db6d8b3f3376ull},
        {0x8baa10,231,4,0,0x08abe318e3494c0dull},
        {0x8bec70,344,4,2,0x7187eb5188a57fdcull},
        {0x8bbf10,247,6,3,0x7d7df6e551c2a258ull},
        {0x822760,51,9,0,0xf0abbc5b4db6ad89ull},
        {0x8c2ec0,21,9,0,0x3ecb507d84686f46ull},
        {0x8bb490,78,9,0,0xdfc587425bd90cefull},
        {0x8277b0,74,9,0,0x4f9883ea11f7a1b1ull},
        {0x8c53b0,60,9,1,0x2817037e6b76f635ull},
        {0x80f440,36,10,1,0x948fab412a8ea574ull},
        {0x80f480,10,11,0,0xd8ebc4f4814226adull},
        {0x80f490,10,11,0,0xa9ffcaf035b27955ull},
        {0x80f4a0,38,11,0,0x261cdf9847e841ebull},
        {0x69b2c0,49,11,0,0x96c2fee7964bde22ull},
        {0xebee80,81,11,0,0xa6037515e850d931ull},
        {0xebc580,125,11,3,0xc15a02d6fb84ee21ull},
        {0xeb9e40,22,14,0,0x5137151154119635ull},
        {0xeb9e60,15,14,0,0x74fd42a89ac5e077ull},
        {0x8be860,146,14,1,0xf62caf47021b0b05ull},
        {0x115b740,50,15,1,0xd93c38400ca30aaeull},
        {0x6b1680,94,16,5,0xd81dec46db16f18aull},
        {0x1166570,211,21,8,0x6389fafb4121bc51ull},
        {0x1161170,163,29,5,0x286e031ff7d8a719ull},
        {0x11597a0,44,34,2,0xd71488a748f2c548ull},
        {0x8c5870,3,36,0,0x69aeb01c23d2a0a9ull},
        {0xc962e0,87,36,0,0xca6275894f7d95ffull},
        {0x11588c0,10,36,1,0xba34b59a54893a7aull},
        {0x11588d0,10,37,1,0x273f38f14ac99dfeull},
        {0x1158890,19,38,1,0x56eda53c5fe7202dull},
        {0x6bd4f0,109,39,1,0x9e1531c3965a0a37ull},
        {0xc358f0,135,40,1,0xc0970439f73e78b8ull},
        {0x8ab440,184,41,1,0x99d6ac9db6b514a1ull},
        {0x8a0eb0,99,42,0,0xd36ecb7e07c2afd9ull},
        {0x8938a0,311,42,4,0x6d2aa95aee98c862ull},
        {0x884de0,21,46,0,0xb7bfb6b2305d5839ull},
        {0x5eb670,87,46,6,0x830dfa42ead46a90ull},
        {0x6ba8c0,86,52,6,0xf07651eb64866506ull},
        {0xeb9cf0,28,58,0,0xc7c4f6d84a309beeull},
        {0xeb9e70,113,58,5,0x687a2e20471f8d72ull},
        {0xebbf40,122,63,2,0x1ebae6acf081f7d2ull},
        {0x8b4cc0,8,65,0,0xf2b27d4ebed98a41ull},
        {0x83e770,144,65,2,0x630cc89a9d097bd9ull},
        {0x1333a9c,20,67,5,0x86dfc0dd0e6088b7ull},
        {0x13370c0,48,72,12,0x2b4260c39a99ce31ull},
        {0x1337120,48,84,12,0x5a907e3af1d7e0fdull},
        {0x13c88e4,16,96,4,0xb3631bda2f40ff1bull},
        {0x13c95e8,48,100,12,0x052767cd0f6afe7cull},
        {0x1375a10,28,112,7,0x03ba6ec9a32427beull},
        {0x1375b4c,16,119,4,0xd49b612ecbeac52full},
        {0x13c88a8,28,123,7,0x7389fbdb5500acfcull},
        {0x1336f38,12,130,3,0xd35ec98c614355a7ull},
        {0x135d454,24,133,6,0x6857b0a82c722df5ull},
        {0x13347dc,12,139,3,0x74c0ae708dbe3f84ull},
        {0xe09022,6,142,1,0x9b38cf96055ba0e7ull},
        {0x8b0b00,6,143,1,0x4e584a3341a35910ull},
        {0x1335c88,4,144,1,0xef7f2f7f6939474full},
    };
    static constexpr unsigned short offsets[]{
        10,65,55,335,46,177,45,115,236,17,8,24,32,78,100,13,19,24,48,70,
        75,11,21,27,43,158,170,183,198,10,78,90,111,152,22,31,5,5,11,20,
        24,35,42,92,138,192,5,17,29,42,54,68,10,21,32,45,55,69,17,55,
        61,82,91,15,23,22,81,0,4,8,12,16,0,4,8,12,16,20,24,28,
        32,36,40,44,0,4,8,12,16,20,24,28,32,36,40,44,0,4,8,12,
        0,4,8,12,16,20,24,28,32,36,40,44,0,4,8,12,16,20,24,0,
        4,8,12,0,4,8,12,16,20,24,0,4,8,0,4,8,12,16,20,0,
        4,8,2,1,0,
    };
    return Check(read,image,regions,offsets);
}
}
