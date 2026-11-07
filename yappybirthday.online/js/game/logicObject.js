function logicObject(main) {
	this.main = main;

	this.cameraFocus = new vec2(0.0,0.0);
	this.cameraWorldLeft;
	this.cameraWorldRight;
	this.cameraWorldTop;
	this.cameraWorldBottom;

	this.scene;
	this.scene_start = new sceneStart();
	this.scene_game = new sceneGame();
	this.scene_party = new sceneParty();
}

logicObject.prototype.initialise = function() {
	this.changeScene(this.scene_start, true);
	//this.changeScene(this.scene_game, true);
	//this.changeScene(this.scene_party, true);
}

logicObject.prototype.update = function() {
	this.updateCameraBounds();
	this.scene.update();
}

logicObject.prototype.updateCameraBounds = function() { //Link up?
	graphics.camera_x = this.cameraFocus.x; 
	graphics.camera_y = this.cameraFocus.y;
	this.cameraWorldLeft = this.cameraFocus.x - (graphics.c_halfwidth * graphics.camera_one_over_zoom);
	this.cameraWorldRight = this.cameraFocus.x + (graphics.c_halfwidth * graphics.camera_one_over_zoom);
	this.cameraWorldTop = this.cameraFocus.y + (graphics.c_halfheight * graphics.camera_one_over_zoom);
	this.cameraWorldBottom = this.cameraFocus.y - (graphics.c_halfheight * graphics.camera_one_over_zoom);
	this.centreScreen = new vec2(graphics.c_halfwidth, graphics.c_halfheight);
}

logicObject.prototype.changeScene = function(scene, require_init) {
	this.scene = scene;
	if(require_init) {
		this.scene.init(this, this.main);
	}
}
