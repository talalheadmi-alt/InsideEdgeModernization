# Implementation Plan

## Overview

Fix the landing hero video so it autoplays on first load. Tasks run in order: exploration test, preservation tests, fix, regression run.

## Tasks

- [x] 1. Write exploration test for the autoplay bug
  - In `landing.component.spec.ts`, mock `matchMedia` so reduced motion is off, spy on `HTMLMediaElement.prototype.play`, render the component
  - Assert the video `muted` property is true and `play()` was called after first render
  - Run on unfixed code and confirm it fails
  - _Requirements: 1.1, 1.2, 1.3_

- [x] 2. Write preservation tests
  - [x] 2.1 Reduced motion on: assert `play()` is not called on load
    - _Requirements: 3.1_
  - [x] 2.2 Toggle pause calls `pause()` and clears the timer; toggle resume calls `play()` and restarts the timer
    - _Requirements: 3.2, 3.3_

- [ ] 3. Fix the video autoplay
  - [x] 3.1 In `landing.component.html`, replace `muted` with `[muted]="true"` and remove `[autoplay]`
    - _Requirements: 2.2_
  - [x] 3.2 In `landing.component.ts`, call `play()` on the video inside `afterNextRender` when motion is not paused, swallowing rejection
    - _Requirements: 2.1, 2.3, 3.4_
  - [ ] 3.3 Confirm the exploration test now passes and preservation tests still pass
    - _Requirements: 2.1, 2.2, 2.3, 3.1, 3.2, 3.3_

- [ ] 4. Checkpoint
  - Run `npm test` in `ui/portal` and check the landing page in a browser with a hard reload

## Notes

- Property-based testing is not used; the behavior is DOM and browser-policy specific.
