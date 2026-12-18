mergeInto(LibraryManager.library, {
  $DRGamely: {
    sdk: null,
    playing: false,
    reportedPlaying: false,
    pending: false,
    platformPaused: false,
    nextAd: Infinity,
    update: function () {
      var playing = this.playing && !this.pending && !this.platformPaused;
      if (this.sdk && playing !== this.reportedPlaying) {
        this.reportedPlaying = playing;
        if (playing) this.sdk.game.start();
        else this.sdk.game.stop();
      }
      this.pauseUnity(this.pending || this.platformPaused);
    }
  },
  DRGamelyReady__deps: ['$DRGamely'],
  DRGamelyReady: function (callback) {
    DRGamely.pauseUnity = function (paused) {
      {{{ makeDynCall('vi', 'callback') }}}(paused ? 1 : 0);
    };
    DRGamely.nextAd = performance.now() + 180000;
    if (!window.Gamely) return;
    window.Gamely.init().then(function (sdk) {
      DRGamely.sdk = sdk;
      sdk.on('pause', function () {
        DRGamely.platformPaused = true;
        DRGamely.update();
      });
      sdk.on('resume', function () {
        DRGamely.platformPaused = false;
        DRGamely.update();
      });
      sdk.game.ready();
      DRGamely.update();
    }).catch(function (error) { console.warn('Gamely initialization:', error); });
  },
  DRGamelyPlaying__deps: ['$DRGamely'],
  DRGamelyPlaying: function (playing) {
    DRGamely.playing = !!playing;
    if (DRGamely.pauseUnity) DRGamely.update();
  },
  DRGamelyAfterSet__deps: ['$DRGamely'],
  DRGamelyAfterSet: function () {
    var state = DRGamely;
    if (!state.sdk || state.sdk.environment.host !== 'gamely' || state.playing ||
        state.pending || state.platformPaused || performance.now() < state.nextAd) return;
    state.pending = true;
    state.update();
    function finish() {
      state.nextAd = performance.now() + 180000;
      state.pending = false;
      state.platformPaused = false;
      state.update();
    }
    Promise.resolve().then(function () { return state.sdk.ads.fullscreen(); }).then(finish, finish);
  }
});
