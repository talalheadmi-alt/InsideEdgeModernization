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
