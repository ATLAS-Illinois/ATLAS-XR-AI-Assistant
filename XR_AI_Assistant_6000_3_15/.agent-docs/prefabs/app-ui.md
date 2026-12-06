# App UI prefabs

Last updated: 2026-09-04

Three prefab assets exist in `Assets/Prefabs`. Their full serialized source was inspected. None declares a source-prefab parent; their contents are serialized locally rather than a direct nested prefab variant in these files. They still reference external materials, fonts, animation controllers, and sample scripts.

| Prefab | Structure / role | Usage |
|---|---|---|
| Default Carousel Picture | One GameObject with RawImage and LayoutElement, placeholder camera texture | Referenced by the main scene's gallery builder; instantiated for captured images |
| Text Tile Button | Six locally serialized objects with Button, TextMeshProUGUI, image/layout components, ISDK RoundedBoxUIProperties, rounded material and animation controller | Referenced by the main scene; reusable menu/card UI |
| Gallery Carousel | Twelve locally serialized objects with Canvas, masking/layout, RawImages and ISDK CarouselView; stock picture-frame textures | Standalone gallery UI asset; the main scene's active gallery is separately serialized and has the custom captured-picture builder |

The main app includes many scene-local objects derived from/referencing ISDK UI examples. Do not assume editing a prefab necessarily updates a scene-local copy; inspect the instance/asset link first.

## Gallery dependencies

CapturedPicturesCarousel (the class in `Assets/Scripts/CarouselManager.cs`) reads PassthroughCameraPictureTaker.CapturedPictures, replaces content children with image-prefab instances, and lets ISDK CarouselView provide movement. It builds on page activation. Images are runtime memory objects rather than imported assets or a persistent photo library.

See [display/input](../systems/display-and-input.md), [camera](../systems/camera-phone-and-navigation.md), and [main scene](../scenes/ui-quest-display.md).
