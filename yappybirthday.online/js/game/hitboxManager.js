function hitboxManagerObject(main, scene) {
	this.main = main;
	this.scene = scene;
	this.degreesToRadians = Math.PI / 180.0;

	this.min = function(a, b) {
		return a <= b ? a : b;
	}

	this.max = function(a, b) {
		return a >= b? a : b;
	}
}

hitboxManagerObject.prototype.init = function() {
	this.hitboxes = [];
	for(var h = 0; h < this.main.max_num_hitboxes; h++) {
		this.hitboxes[h] = new Object();
		this.hitboxes[h].active = false;
	}
}

hitboxManagerObject.prototype.update = function() {
	if(this.main.debug_show_hitboxes) {
		this.drawDebugHitBoxes();
	}
}

hitboxManagerObject.prototype.drawDebugHitBoxes = function() {
	if(typeof this.hitboxes === "undefined") {
		return;
	}

	for(var h = 0; h < this.main.max_num_hitboxes; h++) {
		if(this.hitboxes[h].active) {
			graphics.requestDraw(false, 
				 false, 
				 "whitepixel", 
				 this.hitboxes[h].x, 
				 this.hitboxes[h].y,
				 this.hitboxes[h].w, 
				 this.hitboxes[h].h, 
				 this.hitboxes[h].a, 
				 this.main.depth_hitbox_debug, 
				 0.0,
				 0.1,
				 0.7,
				 0.6,
				 0.0, 
				 0.0,
				 1.0,
				 1.0);										
		}
	}
}

hitboxManagerObject.prototype.createAndRegisterInitialHitboxForPresent = function(present) {
	var params = new Object();
	params.x = present.x;
	params.y = present.y;
	params.scene = this.scene;
	params.present = present;
	return this.createHitBox_PositionDimensionAngle(		false,
															false,
															present.x,
															present.y, 
															this.main.present_width, 
															this.main.present_height, 
															present.angle,
															function(param) {
																param.scene.processPresentHit(param.present, param.x, param.y);
															}, 
															params);
}

hitboxManagerObject.prototype.createHitBox_PositionDimensionAngle = function(persist, sticky, x, y, w, h, a, func_object, param_object) {
	var index = -1;
	for(var b = 0; b < this.main.max_num_hitboxes; b++) {
		if(!this.hitboxes[b].active) {
			this.hitboxes[b].active = true;
			this.hitboxes[b].persists = persist;
			this.hitboxes[b].sticky = sticky;
			this.hitboxes[b].func = func_object;
			this.hitboxes[b].params = param_object;
			this.hitboxes[b].index = h;
			this.calculateHitBoxCollisionData(b, x, y, w, h, a);
			index = b;
			b = this.main.max_num_hitboxes; // Short cut drop out
		}
	}
	return index;
}

hitboxManagerObject.prototype.createHitBox_Extremeties = function(persist, sticky, min_x, max_x, min_y, max_y, func_object, param_object) {
	return this.createHitBox_PositionDimensionAngle(persist, sticky, 0.5 * (min_x + max_x), 0.5 * (min_y + max_y), max_x - min_x, max_y - min_y, 0.0, func_object, param_object);
}

hitboxManagerObject.prototype.calculateHitBoxCollisionData = function(index, centre_x, centre_y, w, h, a) {
	//Calculate the Corner Points
	var half_w = 0.5 * w;
	var half_h = 0.5 * h;

	//Create at origin, pre-rotation
	this.hitboxes[index].x = centre_x;
	this.hitboxes[index].y = centre_y;
	this.hitboxes[index].w = w;
	this.hitboxes[index].h = h;
	this.hitboxes[index].a = a;

	this.hitboxes[index].corners = [];
	this.hitboxes[index].corners[0] = new Object();
	this.hitboxes[index].corners[0].x = -half_w;
	this.hitboxes[index].corners[0].y = half_h;
	this.hitboxes[index].corners[1] = new Object();
	this.hitboxes[index].corners[1].x = half_w;
	this.hitboxes[index].corners[1].y = half_h;
	this.hitboxes[index].corners[2] = new Object();
	this.hitboxes[index].corners[2].x = -half_w;
	this.hitboxes[index].corners[2].y = -half_h;
	this.hitboxes[index].corners[3] = new Object();
	this.hitboxes[index].corners[3].x = half_w;
	this.hitboxes[index].corners[3].y = -half_h;

	var rads = a * this.degreesToRadians;

	//Rotates anti clockwise on positive rads
	for(var c = 0; c < 4; c++) {
		//Rotate
		this.hitboxes[index].corners[c].x = (this.hitboxes[index].corners[c].x * Math.cos(rads)) - (this.hitboxes[index].corners[c].y * Math.sin(rads));
		this.hitboxes[index].corners[c].y = (this.hitboxes[index].corners[c].x * Math.sin(rads)) + (this.hitboxes[index].corners[c].y * Math.cos(rads)); 
		//Translate
		this.hitboxes[index].corners[c].x += centre_x;
		this.hitboxes[index].corners[c].y += centre_y;
	}
}

hitboxManagerObject.prototype.updateBestHitboxForPresent = function(present) {
	this.calculateHitBoxCollisionData(	present.hitbox_index, 
										present.x, 
										present.y, 
										this.main.present_width, 
										this.main.present_height,
										present.angle);
	var params = new Object();
	params.x = present.x;
	params.y = present.y;
	params.scene = this.scene;
	params.present = present;
	this.hitboxes[present.hitbox_index].params = params;
	//Naughty ... 
	this.hitboxes[present.hitbox_index].active = true;
}

hitboxManagerObject.prototype.deregisterHitBox = function(index) {
	this.hitboxes[index].active = false;
}

hitboxManagerObject.prototype.lineRectIntersect = function(x0, y0, x1, y1, corners, hitbox) {
	 //Maybe skip this point inside if is longer than rect is wide
    /*
    if(this.pointInsideRect(x0, y0, hitbox))
                    return true;
    if(this.pointInsideRect(x1, y1, hitbox))
                    return true;
    */
    
    for(var c = 0; c < 4; c++) {
            var n = c + 1;
            if(n == 4)
               	n = 0;
            if(this.lineIntersect(x0, y0, x1, y1, corners[c].x, corners[c].y, corners[n].x, corners[n].y))
            	return true;
    }
    return false;
}

hitboxManagerObject.prototype.lineIntersect = function(x0, y0, x1, y1, x2, y2, x3, y3) {
	    var d = ((x0 - x1) * (y2 - y3)) - ((y0 - y1) * (x2 - x3));
        // If d is zero, there is no intersection
       	if (d == 0) return false
 
        //Calculate the point. Get the x and y
        var pre = (x0*y1 - y0*x1)
        var post = (x2*y3 - y2*x3);
        var x = ( pre * (x2 - x3) - (x0 - x1) * post ) / d;
        var y = ( pre * (y2 - y3) - (y0 - y1) * post ) / d;
 
        // Check if the x and y coordinates are within both lines
        if (x < this.min(x0, x1) || x > this.max(x0, x1) || x < this.min(x2, x3) || x > this.max(x2, x3) )
        	return false;
 
        if (y < this.min(y0, y1) || y > this.max(y0, y1) || y < this.min(y2, y3) || y > this.max(y2, y3) ) 
        	return false;
 
        return true;
}

hitboxManagerObject.prototype.pointInsideRect = function(x, y, hitbox) {
	 //if one line from cebntre to point intersects then must be outside
    for(var c = 0; c < 4; c++) {
                    var n = c + 1;
                    if(n == 4)
						n = 0;
                    if(this.lineIntersect(x, y, hitbox.x, hitbox.y, hitbox.corners[c].x, hitbox.corners[c].y, hitbox.corners[n].x, hitbox.corners[n].y))
                    	return false;
    }
 
	return true;
}

hitboxManagerObject.prototype.checkArrowHitBoxCollision = function(arrow, hitbox) {
	var x0 = arrow.x - (arrow.nx * this.main.half_arrow_length);
	var y0 = arrow.y - (arrow.ny * this.main.half_arrow_length);
	var x1 = arrow.x + (arrow.nx * this.main.half_arrow_length);
	var y1 = arrow.y + (arrow.ny * this.main.half_arrow_length);
	if(this.lineRectIntersect(x0, y0, x1, y1, hitbox.corners, hitbox)) {
		hitbox.func(hitbox.params);
		if(!hitbox.persists) {
			hitbox.active = false;
		}
		return true;
	}
	else {
		return false;
	}
}
