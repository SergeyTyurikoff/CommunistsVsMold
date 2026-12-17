{
    // This script is loaded only by the landscape APK.
    document.body.classList.add('app');
    const overlay = document.createElement('div');
    overlay.id = 'touch-game';
    screenBox.append(overlay);
    const buttons = [
        ['←', 'Влево', 'left'], ['→', 'Вправо', 'right'], ['БЕГ', 'Бег', 'run'],
        ['ПОДКАТ', 'Подкат', 'slide'], ['ПРЫЖОК', 'Прыжок', 'jump'],
        ['ОГОНЬ', 'Стрельба', 'fire'], ['Q', 'Сменить оружие', 'switch'],
        ['ДЕЙСТВИЕ', 'Взаимодействие', 'act'], ['ТАРАН', 'Таран колесницей', 'ram'],
        ['⚡', 'Способность', 'turbo'], ['ПАУЗА', 'Пауза', 'pause']
    ];
    const mapped = {left:0, right:1, run:4, fire:5, ram:5};
    const pointerButtons = new Map();
    const emit = (key, press) => canvas.dispatchEvent(
        new KeyboardEvent(press ? 'keydown' : 'keyup', {code:key, bubbles:true}));
    for (const [label, name, action] of buttons) {
        const button = document.createElement('button');
        button.type = 'button';
        button.dataset.control = action;
        button.textContent = label;
        button.setAttribute('aria-label', name);
        overlay.append(button);
        button.onpointerdown = event => {
            if (!state || state.menu || state.panel) return;
            event.preventDefault();
            canvas.focus({preventScroll:true});
            button.setPointerCapture(event.pointerId);
            const cart = state.id.startsWith('11.') && state.canAim;
            if (action === 'fire' && cart) {
                aim = {x:Math.min(1260,(state.draw.find(m=>m.art==='medusa')?.x??880)+95), y:385};
                tracking = mouseHeld = true;
                pending.mouse = 'aim';
                pointerButtons.set(event.pointerId, 'mounted');
                return;
            }
            if (['jump','slide','act','turbo','switch','pause'].includes(action)) {
                pending.key = action === 'act' ? (state.canAim ? 'secret' : 'next') : action;
                return;
            }
            const letter = state.keys[mapped[action]];
            if (!letter) return;
            const key = letter === '!' ? 'ShiftLeft' : 'Key'+letter;
            pointerButtons.set(event.pointerId, key);
            emit(key,true);
        };
        button.onpointerup = button.onpointercancel = event => {
            const key = pointerButtons.get(event.pointerId);
            pointerButtons.delete(event.pointerId);
            if (key === 'mounted') mouseHeld = false;
            else if (key && ![...pointerButtons.values()].includes(key)) emit(key,false);
        };
    }
    function syncTouch() {
        const play = state && !state.menu && !state.panel && !state.done;
        overlay.hidden = !play;
        overlay.classList.toggle('cart',!!(play&&state.id.startsWith('11.')&&state.canAim));
        overlay.classList.toggle('scene',!!(play&&!state.canAim));
        requestAnimationFrame(syncTouch);
    }
    syncTouch();
}
