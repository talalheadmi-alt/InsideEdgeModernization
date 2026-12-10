describe('view transition probe (temporary)', () => {
  it('runs a bare view transition', async () => {
    const transition = document.startViewTransition(() => undefined);
    let ready = 'pending';
    transition.ready.then(
      () => (ready = 'ready'),
      (error: unknown) => (ready = 'rejected ' + String(error)),
    );
    await transition.finished;
    console.log('probe result: ' + ready);
    expect(true).toBeTrue();
  });
});
