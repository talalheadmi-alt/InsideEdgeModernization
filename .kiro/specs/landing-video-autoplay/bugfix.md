# Bugfix Requirements Document

## Introduction

On the landing page, the hero background video (`/media/network-connections.mp4`) does not start playing automatically on first load. Only the poster image shows until the user clicks the motion toggle. The video is muted and inline, so browsers should allow autoplay. The video must start by itself unless the user prefers reduced motion.

## Bug Analysis

### Current Behavior (Defect)

1.1 WHEN the landing page loads for the first time and reduced motion is not preferred THEN the system shows only the poster image and the background video does not play
1.2 WHEN the landing page loads and the video element is created by Angular THEN the system does not set the `muted` DOM property, so the browser treats the video as unmuted and blocks autoplay
1.3 WHEN `motionPaused` is false after render THEN the system relies on the `autoplay` property binding and never calls `play()` on the video

### Expected Behavior (Correct)

2.1 WHEN the landing page loads for the first time and reduced motion is not preferred THEN the system SHALL start playing the background video automatically without user interaction
2.2 WHEN the video element is created THEN the system SHALL set its `muted` property to true so the browser permits autoplay
2.3 WHEN the page has rendered and `motionPaused` is false THEN the system SHALL call `play()` on the video and ignore a rejected play promise without throwing

### Unchanged Behavior (Regression Prevention)

3.1 WHEN the user prefers reduced motion THEN the system SHALL CONTINUE TO leave the video paused on load and show the poster
3.2 WHEN the user activates the motion toggle to pause THEN the system SHALL CONTINUE TO pause the video and stop the slide timer
3.3 WHEN the user activates the motion toggle to resume THEN the system SHALL CONTINUE TO play the video and restart the slide timer
3.4 WHEN the page is rendered on the server THEN the system SHALL CONTINUE TO render without touching browser-only APIs
