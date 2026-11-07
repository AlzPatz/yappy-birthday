function effectsController(sfx) {
	this.sfx = sfx;
}

effectsController.prototype.trigger = function(label) {
	switch(label) {
		case "program_Start":
			graphics.sfx.setCurrentEffectsState([0.0, 0.0, 0.0, 0.0], [1.0, 1.0, 1.0, 1.0], 0.0, 0.0, 0.0, false);
			graphics.sfx.setShockWaveActive(true);			
			graphics.sfx.setShockWaveTargetGameOnly(false);
			graphics.sfx.setCrtActive(false);
			graphics.sfx.setRenderGuiOverEffects(true);
			graphics.sfx.setBlur(0.0);
		break;
		case "sceneStart_Init":
			//graphics.sfx.setSfxDefaults(); //removed as turns clear colour to black
			graphics.sfx.setCurrentEffectsState([0.0, 0.0, 0.0, 0.0], [1.0, 1.0, 1.0, 1.0], 0, 0, 0.0, false);
			graphics.sfx.setShockWaveActive(true);			
			graphics.sfx.setShockWaveTargetGameOnly(false);
			graphics.sfx.setCrtActive(false);
			graphics.sfx.setRenderGuiOverEffects(false);
			graphics.sfx.setBlur(0.0);
		break;
		default: 
			console.log("SFX label: " + label + " : not found");
		break;
	}
}
