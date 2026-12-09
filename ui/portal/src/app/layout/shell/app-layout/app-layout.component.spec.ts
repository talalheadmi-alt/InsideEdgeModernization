import { AsyncPipe, NgClass } from '@angular/common';
import { Component, NO_ERRORS_SCHEMA } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RouterOutlet, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { DialogService } from '../../../core/services/dialog.service';
import { AppLayoutComponent } from './app-layout.component';

@Component({ selector: 'app-test-page-one', template: 'Page one' })
class PageOneComponent {}

/** Like most setup screens: a `display: contents` host. */
@Component({ selector: 'app-test-page-two', template: 'Page two', host: { class: 'contents' } })
class PageTwoComponent {}

describe('AppLayoutComponent', () => {
  it('closes open dialogs when the signed-in shell is left (sign-out, session ended)', () => {
    const closeAll = jasmine.createSpy('closeAll');
    TestBed.configureTestingModule({
      imports: [AppLayoutComponent],
      providers: [{ provide: DialogService, useValue: { closeAll } }],
    });
    TestBed.overrideComponent(AppLayoutComponent, { set: { imports: [], template: '' } });
    const fixture = TestBed.createComponent(AppLayoutComponent);
    fixture.detectChanges();

    fixture.destroy();

    expect(closeAll).toHaveBeenCalled();
  });

  describe('page change', () => {
    beforeEach(() => {
      TestBed.configureTestingModule({
        providers: [
          provideRouter([
            {
              path: '',
              component: AppLayoutComponent,
              children: [
                { path: 'one', component: PageOneComponent },
                { path: 'two', component: PageTwoComponent },
              ],
            },
          ]),
          { provide: DialogService, useValue: { closeAll: () => undefined } },
        ],
      });
      // The real layout template, without the sidebar, header and customize panel.
      TestBed.overrideComponent(AppLayoutComponent, {
        set: { imports: [NgClass, AsyncPipe, RouterOutlet], schemas: [NO_ERRORS_SCHEMA] },
      });
    });

    /** The element that holds the shell's router outlet and the page. */
    function pageContainer(harness: RouterTestingHarness): HTMLElement {
      const outlet = (harness.fixture.nativeElement as HTMLElement).querySelector('app-layout router-outlet');
      return outlet!.parentElement!;
    }

    it('shows the first page at once (reload, sign-in)', async () => {
      const harness = await RouterTestingHarness.create('/one');

      expect(pageContainer(harness).querySelector('app-test-page-one')).not.toBeNull();
      expect(pageContainer(harness).getAnimations()).toEqual([]);
    });

    it('fades in the next page as in the Apex theme: opacity 0 to 1 in 200 ms, ease-in-out', async () => {
      const harness = await RouterTestingHarness.create('/one');

      await harness.navigateByUrl('/two');

      expect(pageContainer(harness).querySelector('app-test-page-one')).toBeNull();
      expect(pageContainer(harness).querySelector('app-test-page-two')).not.toBeNull();
      const animations = pageContainer(harness).getAnimations();
      expect(animations.length).toBe(1);
      const fade = animations[0].effect as KeyframeEffect;
      expect(fade.getKeyframes().map((frame) => [frame.computedOffset, frame['opacity'], frame['transform']])).toEqual([
        [0, '0', undefined],
        [1, '1', undefined],
      ]);
      expect(fade.getTiming()).toEqual(jasmine.objectContaining({ duration: 200, easing: 'ease-in-out', delay: 0 }));
    });

    it('does not fade when the page stays and only the query string changes', async () => {
      const harness = await RouterTestingHarness.create('/one');
      const page = pageContainer(harness).querySelector('app-test-page-one');

      await harness.navigateByUrl('/one?page=2');

      expect(pageContainer(harness).querySelector('app-test-page-one')).toBe(page);
      expect(pageContainer(harness).getAnimations()).toEqual([]);
    });
  });
});
