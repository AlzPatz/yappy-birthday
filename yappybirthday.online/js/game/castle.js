function castleObject(main) {
	this.main = main;
	this.castle_x = 155.0;
	this.castle_y = -70.0;
	this.castle_w = 180.0;
	this.castle_h = 165.0;
}

castleObject.prototype.update = function() {
	//Draw Castle
	graphics.requestDraw(false, 
		 false, 
		 "castle", 
		 this.castle_x, 
		 this.castle_y,
		 this.castle_w, 
		 this.castle_h, 
		 0.0, 
		 this.main.depth_castle, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}