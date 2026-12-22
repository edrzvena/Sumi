/** Makes the tabs on a page switch their panels. Returns `select(panelId)`. */
export function setUpTabs(onChoose) {
  const tabs = [...document.querySelectorAll('[role="tab"]')];
  const panelOf = (tab) => document.getElementById(tab.getAttribute('aria-controls'));

  function select(tab) {
    for (const other of tabs) {
      const isSelected = other === tab;
      other.setAttribute('aria-selected', isSelected);
      other.tabIndex = isSelected ? 0 : -1;
      panelOf(other).hidden = !isSelected;
    }
  }

  function choose(tab) {
    select(tab);
    onChoose(panelOf(tab).id);
  }

  for (const [i, tab] of tabs.entries()) {
    tab.addEventListener('click', () => choose(tab));
    tab.addEventListener('keydown', ({ key }) => {
      const step = { ArrowRight: 1, ArrowLeft: -1 }[key];
      if (!step) return;
      const next = tabs.at((i + step) % tabs.length);
      choose(next);
      next.focus();
    });
  }
  return (panelId) => select(tabs.find((tab) => panelOf(tab).id === panelId) ?? tabs[0]);
}
