// Reads and restores the page's vertical scroll position for Blazor.
window.scrollMemory = {
	// Current vertical position, in pixels
	get: () => window.scrollY,
	// Jumps instantly to this vertical position
	restore: (y) => window.scrollTo({ top: y, behavior: "instant" })
};
