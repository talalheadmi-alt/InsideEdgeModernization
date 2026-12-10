# Landing Video Autoplay Bugfix Design

## Overview

The landing hero video (`ui/portal/src/app/pages/landing/landing.component.html`) stays on its poster on first load. The fix sets `muted` as a DOM property and calls `play()` once after the first browser render when motion is not paused.

## Glossary

- **Bug_Condition (C)**: Reduced motion is off and the video is still paused after first render.
- **Property (P)**: After first render the video is muted and playing, or a rejected `play()` is swallowed.
- **Preservation**: Reduced-motion, pause, resume and server-render behavior stays the same.
- **motionPaused**: Signal in `LandingComponent` that is true when motion is paused or reduced motion is preferred.

## Bug Details

### Bug Condition

The video loads with the poster and does not play until the user clicks the motion toggle.

```pascal
FUNCTION isBugCondition(X)
  INPUT: X, a landing page load
  OUTPUT: boolean
  RETURN X.reducedMotion = false AND video.paused = true AFTER first render
END FUNCTION
```

### Examples

- Fresh tab, reduced motion off: the poster shows and the video never starts. Expected: it plays.
- Fresh tab, reduced motion on: the poster shows. Expected and unchanged: it stays paused.
- After clicking "Pause page motion" then "Play page motion": the video plays. Unchanged.

## Expected Behavior

### Correct Behavior (Property 1)

For every page load where `isBugCondition` holds on the unfixed code, the fixed page sets `video.muted = true` and calls `play()` after first render, ignoring any rejection. See requirements 2.1, 2.2, 2.3.

### Preservation Requirements

Reduced motion keeps the video paused (3.1). The toggle still pauses and resumes the video and the slide timer (3.2, 3.3). Server rendering does not touch browser APIs (3.4).

## Hypothesized Root Cause

1. Angular compiles the static `muted` attribute without setting the `muted` DOM property, so the browser sees an unmuted video and blocks autoplay.
2. `[autoplay]="!motionPaused()"` is a property binding applied after the element exists. Setting `autoplay` that way does not start playback.
3. Nothing calls `play()` on first render. Only `toggleMotion()` does.

## Fix Implementation

In `landing.component.html`, on the `<video>` element, replace `muted` with `[muted]="true"` and remove `[autoplay]="!motionPaused()"`.

In `landing.component.ts`, extend the existing `afterNextRender` callback:

```ts
afterNextRender(() => {
  if (this.motionPaused()) return;
  this.startTimer();
  const video = this.networkVideo?.nativeElement;
  if (video) {
    video.muted = true;
    void video.play().catch(() => undefined);
  }
});
```

`afterNextRender` runs only in the browser, so server rendering is unaffected. If the browser still rejects `play()` (data saver, low power mode), the poster stays and the toggle button still starts the video.

## Testing Strategy

Property-based testing does not fit this DOM and browser-policy behavior, so example-based Jasmine tests in `landing.component.spec.ts` are used.

### Fix Checking

With reduced motion off, after first render `video.muted` is true and `play()` was called. This test fails on the unfixed code.

### Preservation Checking

With reduced motion on, `play()` is not called on load. Toggle pause calls `pause()`. Toggle resume calls `play()`. Run these on unfixed code first; they pass.

### Integration

Hard reload the landing page in Chrome and confirm the video starts.

## Correctness Properties

No property-based tests apply. The fix is verified with the example-based tests above.
