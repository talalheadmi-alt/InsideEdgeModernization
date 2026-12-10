import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LandingComponent } from './landing.component';

describe('LandingComponent', () => {
  let fixture: ComponentFixture<LandingComponent>;
  let component: LandingComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LandingComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => fixture.destroy());

  it('introduces Inside Edge and links to sign in', () => {
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toContain('INSIDE');
    expect(element.textContent).toContain('One portal. Every operation.');
    expect(element.querySelector<HTMLAnchorElement>('a[href="/signin"]')).not.toBeNull();
  });

  it('lets the visitor select an introduction scene', () => {
    component.selectSlide(1);
    fixture.detectChanges();

    expect(component.activeSlide()).toBe(1);
    expect(fixture.nativeElement.querySelector('#landing-slide-1')?.classList).toContain('is-active');
    expect(fixture.nativeElement.querySelector('#landing-slide-0')?.classList).not.toContain('is-active');
  });

  it('exposes a control that pauses automatic motion', () => {
    if (!component.motionPaused()) component.toggleMotion();
    fixture.detectChanges();

    expect(component.motionPaused()).toBeTrue();
    expect(fixture.nativeElement.querySelector('button[aria-label="Play page motion"]')).not.toBeNull();
  });
});

describe('LandingComponent hero video autoplay (preservation: reduced motion on)', () => {
  let fixture: ComponentFixture<LandingComponent>;
  let playSpy: jasmine.Spy;

  beforeEach(async () => {
    spyOn(window, 'matchMedia').and.callFake(
      (query: string) =>
        ({
          matches: query.includes('prefers-reduced-motion'),
          media: query,
          onchange: null,
          addListener: () => undefined,
          removeListener: () => undefined,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
          dispatchEvent: () => false,
        }) as MediaQueryList,
    );
    playSpy = spyOn(HTMLMediaElement.prototype, 'play').and.returnValue(Promise.resolve());

    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LandingComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => fixture.destroy());

  // Validates: Requirements 3.1
  it('does not call play() on load when reduced motion is on', () => {
    expect(playSpy).not.toHaveBeenCalled();
  });
});

describe('LandingComponent hero video autoplay (bug condition: reduced motion off)', () => {
  let fixture: ComponentFixture<LandingComponent>;
  let playSpy: jasmine.Spy;

  beforeEach(async () => {
    spyOn(window, 'matchMedia').and.callFake(
      (query: string) =>
        ({
          matches: false,
          media: query,
          onchange: null,
          addListener: () => undefined,
          removeListener: () => undefined,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
          dispatchEvent: () => false,
        }) as MediaQueryList,
    );
    playSpy = spyOn(HTMLMediaElement.prototype, 'play').and.returnValue(Promise.resolve());

    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LandingComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => fixture.destroy());

  // Validates: Requirements 1.1, 1.2, 1.3
  it('mutes the hero video and calls play() after first render', () => {
    const video = (fixture.nativeElement as HTMLElement).querySelector<HTMLVideoElement>('video');

    expect(video).not.toBeNull();
    expect(video!.muted).toBeTrue();
    expect(playSpy).toHaveBeenCalled();
  });
});

describe('LandingComponent motion toggle (preservation: reduced motion off)', () => {
  let fixture: ComponentFixture<LandingComponent>;
  let component: LandingComponent;
  let playSpy: jasmine.Spy;
  let pauseSpy: jasmine.Spy;
  let setIntervalSpy: jasmine.Spy;
  let clearIntervalSpy: jasmine.Spy;
  let nextTimerId: number;

  beforeEach(async () => {
    spyOn(window, 'matchMedia').and.callFake(
      (query: string) =>
        ({
          matches: false,
          media: query,
          onchange: null,
          addListener: () => undefined,
          removeListener: () => undefined,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
          dispatchEvent: () => false,
        }) as MediaQueryList,
    );
    playSpy = spyOn(HTMLMediaElement.prototype, 'play').and.returnValue(Promise.resolve());
    pauseSpy = spyOn(HTMLMediaElement.prototype, 'pause').and.callFake(() => undefined);

    nextTimerId = 100;
    setIntervalSpy = spyOn(window, 'setInterval').and.callFake((() => nextTimerId++) as unknown as typeof setInterval);
    clearIntervalSpy = spyOn(window, 'clearInterval').and.callFake(() => undefined);

    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LandingComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();

    // Ignore the initial autoplay/timer start; assert only on toggle behaviour.
    playSpy.calls.reset();
    pauseSpy.calls.reset();
    setIntervalSpy.calls.reset();
    clearIntervalSpy.calls.reset();
  });

  afterEach(() => fixture.destroy());

  // Validates: Requirements 3.2
  it('pausing calls video pause() and clears the slide timer', () => {
    expect(component.motionPaused()).toBeFalse();

    component.toggleMotion();

    expect(component.motionPaused()).toBeTrue();
    expect(pauseSpy).toHaveBeenCalledTimes(1);
    expect(clearIntervalSpy).toHaveBeenCalledTimes(1);
    expect(setIntervalSpy).not.toHaveBeenCalled();
    expect(playSpy).not.toHaveBeenCalled();
  });

  // Validates: Requirements 3.3
  it('resuming calls video play() and restarts the slide timer', () => {
    component.toggleMotion();
    pauseSpy.calls.reset();
    clearIntervalSpy.calls.reset();

    component.toggleMotion();

    expect(component.motionPaused()).toBeFalse();
    expect(playSpy).toHaveBeenCalledTimes(1);
    expect(setIntervalSpy).toHaveBeenCalledTimes(1);
    expect(pauseSpy).not.toHaveBeenCalled();
    expect(clearIntervalSpy).not.toHaveBeenCalled();
  });
});

describe('LandingComponent section links', () => {
  let fixture: ComponentFixture<LandingComponent>;

  async function render(prefersReducedMotion: boolean): Promise<HTMLElement> {
    spyOn(window, 'matchMedia').and.callFake(
      (query: string) =>
        ({
          matches: prefersReducedMotion && query.includes('prefers-reduced-motion'),
          media: query,
          onchange: null,
          addListener: () => undefined,
          removeListener: () => undefined,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
          dispatchEvent: () => false,
        }) as MediaQueryList,
    );
    spyOn(HTMLMediaElement.prototype, 'play').and.returnValue(Promise.resolve());

    await TestBed.configureTestingModule({
      imports: [LandingComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LandingComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  afterEach(() => fixture.destroy());

  it('smoothly scrolls each menu link to its section without leaving the page', async () => {
    const element = await render(false);
    const links = Array.from(element.querySelectorAll<HTMLAnchorElement>('nav[aria-label="Landing page"] a'));

    expect(links.map((link) => link.getAttribute('href'))).toEqual(['#overview', '#capabilities', '#access']);

    for (const link of links) {
      const section = element.querySelector<HTMLElement>(link.getAttribute('href')!)!;
      const scrollSpy = spyOn(section, 'scrollIntoView');
      const focusSpy = spyOn(section, 'focus');
      const click = new MouseEvent('click', { bubbles: true, cancelable: true });

      link.dispatchEvent(click);

      expect(click.defaultPrevented).withContext(link.textContent!).toBeTrue();
      expect(scrollSpy).toHaveBeenCalledOnceWith({ behavior: 'smooth', block: 'start' });
      expect(focusSpy).toHaveBeenCalledOnceWith({ preventScroll: true });
    }
  });

  it('scrolls the logo and skip links to the top of the page in place', async () => {
    const element = await render(false);
    const main = element.querySelector<HTMLElement>('#landing-content')!;
    const scrollSpy = spyOn(main, 'scrollIntoView');
    const links = Array.from(element.querySelectorAll<HTMLAnchorElement>('a[href="#landing-content"]'));

    expect(links.length).toBe(2);
    links.forEach((link) => link.click());

    expect(scrollSpy).toHaveBeenCalledTimes(2);
  });

  it('jumps without animation when the visitor prefers reduced motion', async () => {
    const element = await render(true);
    const section = element.querySelector<HTMLElement>('#capabilities')!;
    const scrollSpy = spyOn(section, 'scrollIntoView');

    element.querySelector<HTMLAnchorElement>('nav a[href="#capabilities"]')!.click();

    expect(scrollSpy).toHaveBeenCalledOnceWith({ behavior: 'instant', block: 'start' });
  });

  it('leaves modified clicks, such as open in new tab, to the browser', async () => {
    const element = await render(false);
    const section = element.querySelector<HTMLElement>('#capabilities')!;
    const scrollSpy = spyOn(section, 'scrollIntoView');
    const click = new MouseEvent('click', { cancelable: true, ctrlKey: true });

    fixture.componentInstance.scrollToSection(click, 'capabilities');

    expect(click.defaultPrevented).toBeFalse();
    expect(scrollSpy).not.toHaveBeenCalled();
  });
});
