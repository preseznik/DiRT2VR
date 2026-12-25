#pragma once
#include <windows.h>
#include <d3d11.h>
#include <openxr/openxr.h>
#include <openxr/openxr_platform.h>
#include <wrl/client.h>
#include <array>
#include <functional>
#include <vector>

// Owns frame resources, not the caller's instance/session/device. No game hooks.
class XrFrames {
public:
    using Logger=void (*)(const char*);
    explicit XrFrames(Logger logger=nullptr):logger_(logger) {}
    XrFrames(const XrFrames&) = delete;
    XrFrames& operator=(const XrFrames&) = delete;
    struct Eye {
        XrSwapchain chain{};
        uint32_t width{},height{};
        std::vector<XrSwapchainImageD3D11KHR> images;
        std::vector<Microsoft::WRL::ComPtr<ID3D11RenderTargetView>> targets;
    };
    using Draw = std::function<void(unsigned,const XrView&,ID3D11RenderTargetView*,uint32_t,uint32_t)>;
    using Prepare = std::function<void(std::array<XrView,2>&)>; // May move the views; they are drawn and submitted as it leaves them.
    struct Screen {
        XrPosef pose{{0,0,0,1},{0,0,-2}};
        XrExtent2Df size{2.4f,1.8f};
    };
    struct Overlay : Screen { Draw draw; bool enabled=true; std::function<void()> unavailable; };
    ~XrFrames();
    bool Initialize(XrInstance instance,XrSystemId system,XrSession session,ID3D11Device* device,float scale,float fovScale=1.f,uint32_t hudWidth=1600,uint32_t hudHeight=1200);
    // screen: a flat virtual-screen frame (full FOV, no HUD); draw renders the screen into both eyes.
    // top: an optional caller-owned quad submitted above every other layer.
    bool Tick(const Draw& draw,const Prepare& prepare={},const Screen* screen=nullptr,const Overlay* overlay=nullptr,const Overlay* panel=nullptr,
              const XrCompositionLayerQuad* top=nullptr);
    bool Exiting() const { return exiting_; }
    uint64_t Submitted() const { return submitted_; }
    bool Visible() const { return visible_; }
    bool CanRecenter() const { return canRecenter_; }
    std::array<uint32_t,4> EyeDimensions() const { return {eyes_[0].width,eyes_[0].height,eyes_[1].width,eyes_[1].height}; }
private:
    bool CreatePanel();
    Microsoft::WRL::ComPtr<ID3D11Device> device_;
    int64_t format_{};
    void Report(const char* format,...);
    bool Check(XrResult result,const char* operation);
    Logger logger_{};
    friend struct XrFramesTestAccess;
    XrInstance instance_{};
    XrSession session_{};
    XrSpace space_{};
    std::array<Eye,4> eyes_; // stereo pair plus transparent HUD
    bool running_{},exiting_{},visible_{};
    bool focused_{},canRecenter_{};
    XrViewStateFlags reportedTrackingFlags_=~XrViewStateFlags{};
    unsigned trackingReports_{};
    bool hudPlacementReported_{};
    uint64_t submitted_{};
    float fovScale_=1.f;
};
