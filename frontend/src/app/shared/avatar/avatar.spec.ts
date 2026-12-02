import { TestBed } from '@angular/core/testing';
import { Avatar } from './avatar';

describe('Avatar', () => {
  async function render(photoUrl: string | null) {
    const fixture = TestBed.createComponent(Avatar);
    fixture.componentRef.setInput('name', 'Ana Maria Souza');
    fixture.componentRef.setInput('photoUrl', photoUrl);
    await fixture.whenStable();
    return fixture;
  }

  it('shows the initials without a photo', async () => {
    const element = (await render(null)).nativeElement as HTMLElement;
    expect(element.querySelector('img')).toBeNull();
    expect(element.textContent?.trim()).toBe('AS');
  });

  it('shows the photo, and falls back to the initials if it fails to load', async () => {
    const fixture = await render('/images/chefs/ana-souza.jpg');
    const element = fixture.nativeElement as HTMLElement;
    const img = element.querySelector('img')!;
    expect(img.getAttribute('src')).toBe('/images/chefs/ana-souza.jpg');

    img.dispatchEvent(new Event('error'));
    await fixture.whenStable();
    expect(element.querySelector('img')).toBeNull();
    expect(element.textContent?.trim()).toBe('AS');
  });
});
